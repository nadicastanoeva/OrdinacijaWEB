using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using OrdinacijaWEB.Models;
using OrdinacijaWEB.Repositories;
using OrdinacijaWEB.Utils;
using System.Net.Http.Json;

namespace OrdinacijaWEB.Controllers
{
    [Authorize(Roles = "Doctor,Administrator")]
    public class WorkingHoursController : Controller
    {
        private readonly IDoctorWorkingHoursRepository _workingHoursRepository;
        private readonly IAppointmentRepository _appointmentRepository;
        private readonly HttpClient _httpClient;

        public WorkingHoursController(
            IDoctorWorkingHoursRepository workingHoursRepository,
            IAppointmentRepository appointmentRepository,
            IHttpClientFactory httpClientFactory)
        {
            _workingHoursRepository = workingHoursRepository;
            _appointmentRepository = appointmentRepository;
            _httpClient = httpClientFactory.CreateClient("OrdinacijaAPI");
        }

        private async Task<int> ResolveDoctorIdAsync(int? doctorId)
        {
            if (User.IsInRole("Doctor"))
            {
                var docClaim = User.FindFirst("DoctorId")?.Value;
                if (int.TryParse(docClaim, out int docId))
                {
                    return docId;
                }

                var doctors = await _appointmentRepository.GetDoctorsAsync();
                var doctor = DoctorMatcher.FindByUsername(doctors, User.Identity?.Name);
                return doctor?.Id ?? 0;
            }

            return doctorId ?? 0;
        }

        public async Task<IActionResult> Index(int? doctorId)
        {
            int resolvedDoctorId = await ResolveDoctorIdAsync(doctorId);

            if (User.IsInRole("Administrator"))
            {
                var doctors = await _appointmentRepository.GetDoctorsAsync();
                ViewBag.Doctors = doctors?.Select(d => new SelectListItem
                {
                    Value = d.Id.ToString(),
                    Text = !string.IsNullOrEmpty(d.FirstName) ? $"{d.FirstName} {d.LastName}" : d.FullName ?? $"Doctor #{d.Id}",
                    Selected = d.Id == resolvedDoctorId
                }).ToList() ?? new List<SelectListItem>();
            }

            ViewBag.SelectedDoctorId = resolvedDoctorId;

            if (resolvedDoctorId <= 0)
            {
                return View(new WorkingHoursPageViewModel());
            }

            var doctor = await _httpClient.GetFromJsonAsync<Doctor>($"api/doctors/{resolvedDoctorId}");

            var fromDate = DateTime.Today;
            var toDate = DateTime.Today.AddDays(90);
            var exceptions = await _workingHoursRepository.GetByDoctorAndRangeAsync(resolvedDoctorId, fromDate, toDate);

            var model = new WorkingHoursPageViewModel
            {
                DoctorId = resolvedDoctorId,
                DefaultStartTime = doctor?.WorkStartTime ?? new TimeSpan(8, 0, 0),
                DefaultEndTime = doctor?.WorkEndTime ?? new TimeSpan(16, 0, 0),
                DefaultWorkDays = string.IsNullOrWhiteSpace(doctor?.WorkDays) ? "1,2,3,4,5" : doctor.WorkDays,
                Exceptions = exceptions.OrderBy(e => e.WorkDate).ToList()
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveDefaultHours(int doctorId, string startTime, string endTime, string? workDays)
        {
            var doctor = await _httpClient.GetFromJsonAsync<Doctor>($"api/doctors/{doctorId}");
            if (doctor == null)
            {
                return Json(new { success = false, message = "Doctor not found." });
            }

            doctor.WorkStartTime = TimeSpan.Parse(startTime);
            doctor.WorkEndTime = TimeSpan.Parse(endTime);
            doctor.WorkDays = string.IsNullOrWhiteSpace(workDays) ? "" : workDays;

            var response = await _httpClient.PutAsJsonAsync($"api/doctors/{doctorId}", doctor);
            return Json(new { success = response.IsSuccessStatusCode });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddException(int doctorId, DateTime workDate, bool isDayOff, string? startTime, string? endTime)
        {
            var entry = new DoctorWorkingHours
            {
                DoctorId = doctorId,
                WorkDate = workDate.Date,
                IsDayOff = isDayOff,
                StartTime = isDayOff || string.IsNullOrEmpty(startTime) ? null : TimeSpan.Parse(startTime),
                EndTime = isDayOff || string.IsNullOrEmpty(endTime) ? null : TimeSpan.Parse(endTime)
            };

            bool success = await _workingHoursRepository.UpsertAsync(entry);
            return Json(new { success });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveException(int doctorId, DateTime workDate)
        {
            bool success = await _workingHoursRepository.DeleteAsync(doctorId, workDate);
            return Json(new { success });
        }

        [HttpGet]
        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> Deleted(int doctorId)
        {
            if (doctorId <= 0)
            {
                return RedirectToAction(nameof(Index));
            }

            var doctor = await _httpClient.GetFromJsonAsync<Doctor>($"api/doctors/{doctorId}");
            ViewBag.DoctorId = doctorId;
            ViewBag.DoctorName = doctor != null ? $"{doctor.FirstName} {doctor.LastName}".Trim() : $"Doctor #{doctorId}";

            var items = await _workingHoursRepository.GetDeletedAsync(doctorId);
            return View(items);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> Restore(int id, int doctorId)
        {
            bool success = await _workingHoursRepository.RestoreAsync(id);

            if (success)
                TempData["Success"] = "Working hours exception restored.";
            else
                TempData["Error"] = "Error restoring working hours exception.";

            return RedirectToAction(nameof(Deleted), new { doctorId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> PermanentDelete(int id, int doctorId)
        {
            bool success = await _workingHoursRepository.PermanentDeleteAsync(id);

            if (success)
                TempData["Success"] = "Working hours exception permanently deleted.";
            else
                TempData["Error"] = "Error permanently deleting working hours exception.";

            return RedirectToAction(nameof(Deleted), new { doctorId });
        }
    }
}