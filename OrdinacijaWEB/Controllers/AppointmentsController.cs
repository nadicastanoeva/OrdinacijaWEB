using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using OrdinacijaWEB.Models;
using OrdinacijaWEB.Repositories;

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
            var doctors = await _repository.GetDoctorsAsync();
            var specialties = await _repository.GetSpecialtiesAsync();

            ViewBag.Doctors = doctors?.Select(d => new SelectListItem
            {
                Value = d.Id.ToString(),
                Text = !string.IsNullOrEmpty(d.FirstName) ? $"{d.FirstName} {d.LastName}" : d.FullName ?? $"Doctor #{d.Id}"
            }).ToList() ?? new List<SelectListItem>();

            ViewBag.Specialties = specialties?.ToList() ?? new List<string>();
            ViewBag.Statuses = new List<string> { "Scheduled", "In Progress", "Completed", "Cancelled" };

            return View();
        }

        [HttpGet]
        public async Task<IActionResult> GetAppointmentsTable(AppointmentFilterModel filter)
        {
            var appointments = await _repository.GetFilteredAppointmentsAsync(filter);
            return PartialView("_AppointmentsTablePartial", appointments ?? new List<AppointmentViewModel>());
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
                await PopulateDropdownsAsync(model.PatientId);
                return View(model);
            }

            // ВАЖНО: Датумот останува само датум без додавање на времето
            model.AppointmentDate = model.AppointmentDate.Date;

            bool success = await _repository.CreateAsync(model);
            if (success)
            {
                return RedirectToAction(nameof(Index));
            }

            ModelState.AddModelError("", "Unable to schedule appointment. The doctor or patient may already have an appointment at this time, or an API error occurred.");
            await PopulateDropdownsAsync(model.PatientId);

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

        [HttpGet]
        public async Task<IActionResult> GetAvailableSlots(int doctorId, DateTime date)
        {
            var occupiedTimes = await _repository.GetOccupiedSlotsAsync(doctorId, date) ?? new List<string>();

            var allSlots = new List<object>();
            var startTime = new TimeSpan(8, 0, 0);
            var endTime = new TimeSpan(16, 30, 0);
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

        private async Task PopulateDropdownsAsync(int selectedPatientId = 0)
        {
            var doctors = await _repository.GetDoctorsAsync();
            ViewBag.Doctors = doctors?.Select(d => new SelectListItem
            {
                Value = d.Id.ToString(),
                Text = !string.IsNullOrEmpty(d.FirstName) ? $"{d.FirstName} {d.LastName}" : d.FullName ?? $"Doctor #{d.Id}"
            }).ToList() ?? new List<SelectListItem>();

            var patients = await _repository.GetPatientsAsync();

            // Чување на името за Select2 доколку има избрано пациент при грешка
            if (selectedPatientId > 0 && patients != null)
            {
                var patient = patients.FirstOrDefault(p => p.Id == selectedPatientId);
                if (patient != null)
                {
                    ViewBag.SelectedPatientName = $"{patient.FirstName} {patient.LastName} (EMBG: {patient.EMBG})";
                }
            }

            ViewBag.Statuses = new List<string> { "Scheduled", "In Progress", "Completed", "Cancelled" };
        }
    }
}