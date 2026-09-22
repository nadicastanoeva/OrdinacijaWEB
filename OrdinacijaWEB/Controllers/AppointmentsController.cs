using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using OrdinacijaWEB.Models;
using OrdinacijaWEB.Repositories;
using OrdinacijaWEB.Utils;

namespace OrdinacijaWEB.Controllers
{
    public class AppointmentsController : Controller
    {
        private readonly IAppointmentRepository _repository;

        public AppointmentsController(IAppointmentRepository repository)
        {
            _repository = repository;
        }

        public async Task<IActionResult> Index()
        {
            try
            {
                var doctors = await _repository.GetDoctorsAsync();
                var specialties = await _repository.GetSpecialtiesAsync();

                ViewBag.Doctors = doctors?.Select(d => new SelectListItem
                {
                    Value = d.Id.ToString(),
                    Text = !string.IsNullOrEmpty(d.FirstName) ? $"{d.FirstName} {d.LastName}" : d.FullName ?? $"Doctor #{d.Id}"
                }).ToList() ?? new List<SelectListItem>();

                ViewBag.Specialties = specialties?.ToList() ?? new List<string>();

                if (User.IsInRole("Doctor"))
                {
                    var docClaim = User.FindFirst("DoctorId")?.Value;
                    if (int.TryParse(docClaim, out int docId))
                    {
                        ViewBag.CurrentDoctorId = docId;
                    }
                    else
                    {
                        var doctor = DoctorMatcher.FindByUsername(doctors, User.Identity?.Name);
                        if (doctor != null)
                        {
                            ViewBag.CurrentDoctorId = doctor.Id;
                        }
                    }
                }
            }
            catch
            {
                ViewBag.Doctors = new List<SelectListItem>();
                ViewBag.Specialties = new List<string>();
            }

            ViewBag.Statuses = new List<string> { "Scheduled", "In Progress", "Completed", "Canceled" };
            return View();
        }

        [HttpGet]
        public async Task<IActionResult> GetAppointmentsTable(AppointmentFilterModel filter)
        {
            try
            {
                if (User.IsInRole("Doctor"))
                {
                    var docClaim = User.FindFirst("DoctorId")?.Value;
                    if (int.TryParse(docClaim, out int docId))
                    {
                        filter.DoctorId = docId;
                    }
                    else
                    {
                        var doctors = await _repository.GetDoctorsAsync();
                        var doctor = DoctorMatcher.FindByUsername(doctors, User.Identity?.Name);
                        if (doctor != null)
                        {
                            filter.DoctorId = doctor.Id;
                        }
                    }
                }

                var appointments = await _repository.GetFilteredAppointmentsAsync(filter);
                return PartialView("_AppointmentsTablePartial", appointments ?? new List<AppointmentViewModel>());
            }
            catch
            {
                return StatusCode(500, "Error connecting to API");
            }
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            await PopulateDropdownsAsync();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(AppointmentCreateViewModel model)
        {
            if (!ModelState.IsValid)
            {
                await PopulateDropdownsAsync(0, model.DoctorId);
                return View(model);
            }

            model.AppointmentDate = model.AppointmentDate.Date;

            bool success = await _repository.CreateAsync(model);
            if (success)
            {
                return RedirectToAction(nameof(Index));
            }

            ModelState.AddModelError("", "Unable to schedule appointment. The doctor or patient may already have an appointment at this time, or an API error occurred.");
            await PopulateDropdownsAsync(model.PatientId, model.DoctorId);

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            if (id <= 0)
            {
                return RedirectToAction(nameof(Index));
            }

            var appointment = await _repository.GetByIdAsync(id);
            if (appointment == null)
            {
                return NotFound();
            }

            appointment.Id = id;
            await PopulateDropdownsAsync(appointment.PatientId, appointment.DoctorId);
            return View(appointment);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, AppointmentViewModel model)
        {
            if (id <= 0)
            {
                return RedirectToAction(nameof(Index));
            }

            model.Id = id;

            if (!ModelState.IsValid)
            {
                await PopulateDropdownsAsync(model.PatientId, model.DoctorId);
                return View(model);
            }

            model.AppointmentDate = model.AppointmentDate.Date;

            bool success = await _repository.UpdateAsync(model);
            if (success)
            {
                return RedirectToAction(nameof(Index));
            }

            ModelState.AddModelError("", "Unable to update appointment. An API error occurred or time slot is taken.");
            await PopulateDropdownsAsync(model.PatientId, model.DoctorId);

            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            bool success = await _repository.DeleteAsync(id);
            if (success)
            {
                return Json(new { success = true });
            }
            return Json(new { success = false, message = "An error occurred while deleting the appointment." });
        }

        [HttpGet]
        public async Task<IActionResult> SearchPatients(string term)
        {
            var patients = await _repository.GetPatientsAsync();
            if (patients == null)
            {
                return Json(new List<object>());
            }

            if (!string.IsNullOrWhiteSpace(term))
            {
                patients = patients.Where(p =>
                    (!string.IsNullOrEmpty(p.FirstName) && p.FirstName.Contains(term, StringComparison.OrdinalIgnoreCase)) ||
                    (!string.IsNullOrEmpty(p.LastName) && p.LastName.Contains(term, StringComparison.OrdinalIgnoreCase)) ||
                    (!string.IsNullOrEmpty(p.EMBG) && p.EMBG.Contains(term))).ToList();
            }

            var result = patients.Select(p => new
            {
                id = p.Id,
                text = $"{p.FirstName} {p.LastName} (EMBG: {p.EMBG})"
            });

            return Json(result);
        }

        private static bool IsWorkingDay(Doctor? doctor, DateTime date)
        {
            var workDaysRaw = string.IsNullOrWhiteSpace(doctor?.WorkDays) ? "1,2,3,4,5" : doctor.WorkDays;
            var workDays = workDaysRaw.Split(',', StringSplitOptions.RemoveEmptyEntries).ToHashSet();

            // ISO: Monday=1 ... Sunday=7
            int isoDay = ((int)date.DayOfWeek == 0) ? 7 : (int)date.DayOfWeek;
            return workDays.Contains(isoDay.ToString());
        }

        [HttpGet]
        public async Task<IActionResult> GetAvailableSlots(int doctorId, DateTime date)
        {
            var doctors = await _repository.GetDoctorsAsync();
            var doctor = doctors?.FirstOrDefault(d => d.Id == doctorId);

            if (!IsWorkingDay(doctor, date))
            {
                return Json(new List<object>());
            }

            var occupiedTimes = await _repository.GetOccupiedSlotsAsync(doctorId, date) ?? new List<string>();

            var allSlots = new List<object>();
            var startTime = doctor?.WorkStartTime ?? new TimeSpan(8, 0, 0);
            var endTime = doctor?.WorkEndTime ?? new TimeSpan(16, 30, 0);
            var interval = TimeSpan.FromMinutes(30);

            for (var time = startTime; time <= endTime; time = time.Add(interval))
            {
                string formattedTime = time.ToString(@"hh\:mm");
                bool isOccupied = occupiedTimes.Contains(formattedTime);

                allSlots.Add(new
                {
                    time = formattedTime,
                    isAvailable = !isOccupied
                });
            }

            return Json(allSlots);
        }

        [Authorize(Roles = "Doctor,Administrator")]
        [HttpPost]
        public async Task<IActionResult> StartExam(int id)
        {
            var appointment = await _repository.GetByIdAsync(id);
            if (appointment == null)
            {
                return Json(new { success = false, message = "Appointment not found." });
            }

            if (appointment.Status != "Scheduled")
            {
                return Json(new { success = false, message = "Only a scheduled appointment can be started." });
            }

            appointment.Id = id;
            appointment.Status = "In Progress";

            bool success = await _repository.UpdateAsync(appointment);
            if (!success)
            {
                return Json(new { success = false, message = "Unable to update appointment status." });
            }

            return Json(new { success = true });
        }

        [Authorize(Roles = "Doctor,Administrator")]
        [HttpPost]
        public async Task<IActionResult> CompleteExam(int id, string notes)
        {
            var appointment = await _repository.GetByIdAsync(id);
            if (appointment == null)
            {
                return Json(new { success = false, message = "Appointment not found." });
            }

            if (appointment.Status != "In Progress")
            {
                return Json(new { success = false, message = "Only an appointment 'In Progress' can be completed." });
            }

            appointment.Id = id;
            appointment.Status = "Completed";
            appointment.Notes = notes;

            bool success = await _repository.UpdateAsync(appointment);
            if (!success)
            {
                return Json(new { success = false, message = "Unable to update appointment status." });
            }

            return Json(new { success = true });
        }

        [Authorize]
        [HttpGet]
        public async Task<IActionResult> FreeSlots()
        {
            var doctors = await _repository.GetDoctorsAsync();
            ViewBag.Doctors = doctors?.Select(d => new SelectListItem
            {
                Value = d.Id.ToString(),
                Text = !string.IsNullOrEmpty(d.FirstName) ? $"{d.FirstName} {d.LastName}" : d.FullName ?? $"Doctor #{d.Id}"
            }).ToList() ?? new List<SelectListItem>();

            var specialties = await _repository.GetSpecialtiesAsync();
            ViewBag.Specialties = specialties?.ToList() ?? new List<string>();

            return View();
        }

        [Authorize]
        [HttpGet]
        public async Task<IActionResult> GetFreeSlots(int doctorId, DateTime date)
        {
            var doctors = await _repository.GetDoctorsAsync();
            var doctor = doctors?.FirstOrDefault(d => d.Id == doctorId);

            if (!IsWorkingDay(doctor, date))
            {
                return Json(new List<string>());
            }

            var occupiedTimes = await _repository.GetOccupiedSlotsAsync(doctorId, date) ?? new List<string>();

            var startTime = doctor?.WorkStartTime ?? new TimeSpan(8, 0, 0);
            var endTime = doctor?.WorkEndTime ?? new TimeSpan(16, 0, 0);
            var interval = TimeSpan.FromMinutes(30);

            var freeSlots = new List<string>();
            for (var time = startTime; time < endTime; time = time.Add(interval))
            {
                string formattedTime = time.ToString(@"hh\:mm");
                if (!occupiedTimes.Contains(formattedTime))
                {
                    freeSlots.Add(formattedTime);
                }
            }

            return Json(freeSlots);
        }

        private async Task PopulateDropdownsAsync(int selectedPatientId = 0, int selectedDoctorId = 0)
        {
            var doctors = await _repository.GetDoctorsAsync();
            ViewBag.Doctors = doctors?.Select(d => new SelectListItem
            {
                Value = d.Id.ToString(),
                Text = !string.IsNullOrEmpty(d.FirstName) ? $"{d.FirstName} {d.LastName}" : d.FullName ?? $"Doctor #{d.Id}",
                Selected = (d.Id == selectedDoctorId)
            }).ToList() ?? new List<SelectListItem>();

            var patients = await _repository.GetPatientsAsync();

            if (selectedPatientId > 0 && patients != null)
            {
                var patient = patients.FirstOrDefault(p => p.Id == selectedPatientId);
                if (patient != null)
                {
                    ViewBag.SelectedPatientName = $"{patient.FirstName} {patient.LastName} (EMBG: {patient.EMBG})";
                }
            }

            ViewBag.Statuses = new List<string> { "Scheduled", "In Progress", "Completed", "Canceled" };
        }
    }
}