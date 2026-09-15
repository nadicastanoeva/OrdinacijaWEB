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
            var doctors = await _repository.GetDoctorsAsync();
            ViewBag.Doctors = doctors?.Select(d => new SelectListItem
            {
                Value = d.Id.ToString(),
                Text = !string.IsNullOrEmpty(d.FirstName) ? $"{d.FirstName} {d.LastName}" : d.FullName ?? $"Doctor #{d.Id}"
            }).ToList() ?? new List<SelectListItem>();

            ViewBag.Statuses = new List<string> { "Scheduled", "In Progress", "Completed", "Cancelled" };

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(AppointmentCreateViewModel model)
        {
            if (!ModelState.IsValid)
            {
                var doctors = await _repository.GetDoctorsAsync();
                ViewBag.Doctors = doctors?.Select(d => new SelectListItem
                {
                    Value = d.Id.ToString(),
                    Text = !string.IsNullOrEmpty(d.FirstName) ? $"{d.FirstName} {d.LastName}" : d.FullName ?? $"Doctor #{d.Id}"
                }).ToList() ?? new List<SelectListItem>();

                ViewBag.Statuses = new List<string> { "Scheduled", "In Progress", "Completed", "Cancelled" };
                return View(model);
            }

            bool success = await _repository.CreateAsync(model);
            if (success)
            {
                return RedirectToAction(nameof(Index));
            }

            ModelState.AddModelError("", "Error creating appointment via API.");

            var allDoctors = await _repository.GetDoctorsAsync();
            ViewBag.Doctors = allDoctors?.Select(d => new SelectListItem
            {
                Value = d.Id.ToString(),
                Text = !string.IsNullOrEmpty(d.FirstName) ? $"{d.FirstName} {d.LastName}" : d.FullName ?? $"Doctor #{d.Id}"
            }).ToList() ?? new List<SelectListItem>();
            ViewBag.Statuses = new List<string> { "Scheduled", "In Progress", "Completed", "Cancelled" };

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
    }
}