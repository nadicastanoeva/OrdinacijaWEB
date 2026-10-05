using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrdinacijaWEB.Models;
using OrdinacijaWEB.Repositories;

namespace OrdinacijaWEB.Controllers
{
    // Pacientot moze da go prezakaze ili otkaze SAMO svojot termin (status Scheduled, vo idnina).
    [Authorize(Roles = "Patient")]
    public class MyAppointmentsController : Controller
    {
        private static readonly TimeSpan SlotLength = TimeSpan.FromMinutes(30);

        private readonly IAppointmentRepository _repository;
        private readonly IDoctorWorkingHoursRepository _workingHoursRepository;

        public MyAppointmentsController(IAppointmentRepository repository,
            IDoctorWorkingHoursRepository workingHoursRepository)
        {
            _repository = repository;
            _workingHoursRepository = workingHoursRepository;
        }

        [HttpGet]
        public async Task<IActionResult> Reschedule(int id)
        {
            var (appointment, error) = await LoadOwnAppointmentAsync(id);
            if (appointment == null)
            {
                TempData["Error"] = error;
                return RedirectToAction("Index", "Appointments");
            }

            return View(appointment);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reschedule(int id, DateTime date, string time)
        {
            var (appointment, error) = await LoadOwnAppointmentAsync(id);
            if (appointment == null)
            {
                TempData["Error"] = error;
                return RedirectToAction("Index", "Appointments");
            }

            date = date.Date;

            if (!TimeSpan.TryParse(time, out var newTime))
            {
                ModelState.AddModelError(string.Empty, "Please select a time slot.");
                return View(appointment);
            }

            if (date + newTime < DateTime.Now)
            {
                ModelState.AddModelError(string.Empty, "Appointment cannot be scheduled in the past.");
                return View(appointment);
            }

            bool unchanged = appointment.AppointmentDate.Date == date && appointment.AppointmentTime == newTime;
            if (unchanged)
            {
                ModelState.AddModelError(string.Empty, "Please choose a different date or time.");
                return View(appointment);
            }

            var hoursError = await ValidateWithinWorkingHoursAsync(appointment.DoctorId, date, newTime);
            if (hoursError != null)
            {
                ModelState.AddModelError(string.Empty, hoursError);
                return View(appointment);
            }

            var occupied = await _repository.GetOccupiedSlotsAsync(appointment.DoctorId, date, id) ?? new List<string>();
            if (occupied.Contains(newTime.ToString(@"hh\:mm")))
            {
                ModelState.AddModelError(string.Empty, "This time slot is already taken. Please pick another one.");
                return View(appointment);
            }

            appointment.AppointmentDate = date;
            appointment.AppointmentTime = newTime;
            appointment.Status = "Scheduled";

            bool success = await _repository.UpdateAsync(appointment);
            if (!success)
            {
                ModelState.AddModelError(string.Empty, "The appointment could not be rescheduled. The time slot may be taken.");
                return View(appointment);
            }

            TempData["Success"] = "Your appointment has been rescheduled.";
            return RedirectToAction("Index", "Appointments");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id)
        {
            var (appointment, error) = await LoadOwnAppointmentAsync(id);
            if (appointment == null)
            {
                TempData["Error"] = error;
                return RedirectToAction("Index", "Appointments");
            }

            appointment.Status = "Canceled";

            bool success = await _repository.UpdateAsync(appointment);
            if (success)
                TempData["Success"] = "Your appointment has been canceled.";
            else
                TempData["Error"] = "The appointment could not be canceled. Please try again.";

            return RedirectToAction("Index", "Appointments");
        }

        // ---------- helpers ----------

        private async Task<(AppointmentViewModel? appointment, string error)> LoadOwnAppointmentAsync(int id)
        {
            if (id <= 0)
                return (null, "Appointment not found.");

            if (!int.TryParse(User.FindFirst("PatientId")?.Value, out int patientId))
                return (null, "Your account is not linked to a patient record.");

            var appointment = await _repository.GetByIdAsync(id);
            if (appointment == null)
                return (null, "Appointment not found.");

            appointment.Id = id;

            if (appointment.PatientId != patientId)
                return (null, "You can only change your own appointments.");

            if (appointment.Status != "Scheduled")
                return (null, "Only scheduled appointments can be changed.");

            if (appointment.AppointmentDate.Date + appointment.AppointmentTime < DateTime.Now)
                return (null, "Past appointments cannot be changed.");

            return (appointment, string.Empty);
        }

        private async Task<string?> ValidateWithinWorkingHoursAsync(int doctorId, DateTime date, TimeSpan time)
        {
            var doctors = await _repository.GetDoctorsAsync();
            var doctor = doctors?.FirstOrDefault(d => d.Id == doctorId);

            var exceptions = await _workingHoursRepository.GetByDoctorAndRangeAsync(doctorId, date.Date, date.Date);
            var exception = exceptions?.FirstOrDefault(e => e.WorkDate.Date == date.Date);

            if (exception != null && exception.IsDayOff)
                return "The doctor does not work on the selected date.";

            TimeSpan? exceptionStart = exception?.StartTime;
            TimeSpan? exceptionEnd = exception?.EndTime;

            if (exceptionStart == null)
            {
                var workDaysRaw = string.IsNullOrWhiteSpace(doctor?.WorkDays) ? "1,2,3,4,5" : doctor!.WorkDays;
                var workDays = workDaysRaw.Split(',', StringSplitOptions.RemoveEmptyEntries).ToHashSet();
                int isoDay = date.DayOfWeek == DayOfWeek.Sunday ? 7 : (int)date.DayOfWeek;

                if (!workDays.Contains(isoDay.ToString()))
                    return "The doctor does not work on the selected date.";
            }

            var start = exceptionStart ?? doctor?.WorkStartTime ?? new TimeSpan(8, 0, 0);
            var end = exceptionEnd ?? doctor?.WorkEndTime ?? new TimeSpan(16, 0, 0);

            if (time < start || time + SlotLength > end)
                return $"The selected time is outside the doctor's working hours ({start:hh\\:mm} - {end:hh\\:mm}).";

            return null;
        }
    }
}