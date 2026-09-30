using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrdinacijaWEB.Models;
using OrdinacijaWEB.Repositories;
using OrdinacijaWEB.Utils;
using System.Net.Http.Json;
using System.Text.RegularExpressions;

namespace OrdinacijaWEB.Controllers
{
    [Authorize(Roles = "Doctor,Administrator")]
    public class WorkingHoursController : Controller
    {
        private static readonly Regex WorkDaysPattern = new(@"^[1-7](,[1-7])*$", RegexOptions.Compiled);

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

        private async Task<Doctor?> LoadDoctorAsync(int doctorId)
        {
            try
            {
                return await _httpClient.GetFromJsonAsync<Doctor>($"api/doctors/{doctorId}");
            }
            catch (HttpRequestException)
            {
                return null;
            }
        }

        public async Task<IActionResult> Index(int? doctorId)
        {
            int resolvedDoctorId = await ResolveDoctorIdAsync(doctorId);

            if (User.IsInRole("Administrator"))
            {
                var doctors = await _appointmentRepository.GetDoctorsAsync();
                ViewBag.DoctorList = (doctors ?? Enumerable.Empty<Doctor>())
                    .OrderBy(d => d.LastName)
                    .ThenBy(d => d.FirstName)
                    .ToList();
            }

            ViewBag.SelectedDoctorId = 0;

            if (resolvedDoctorId <= 0)
            {
                return View(new WorkingHoursPageViewModel());
            }

            var doctor = await LoadDoctorAsync(resolvedDoctorId);
            if (doctor == null)
            {
                ViewBag.LoadError = true;
                return View(new WorkingHoursPageViewModel());
            }

            ViewBag.SelectedDoctorId = resolvedDoctorId;
            ViewBag.DoctorName = $"Dr. {doctor.FullName}";
            ViewBag.DoctorSpecialty = doctor.Specialty;

            var fromDate = DateTime.Today;
            var toDate = DateTime.Today.AddDays(90);
            var exceptions = await _workingHoursRepository.GetByDoctorAndRangeAsync(resolvedDoctorId, fromDate, toDate);

            var model = new WorkingHoursPageViewModel
            {
                DoctorId = resolvedDoctorId,
                DefaultStartTime = doctor.WorkStartTime,
                DefaultEndTime = doctor.WorkEndTime,
                DefaultWorkDays = string.IsNullOrWhiteSpace(doctor.WorkDays) ? "1,2,3,4,5" : doctor.WorkDays,
                Exceptions = exceptions.OrderBy(e => e.WorkDate).ToList()
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveDefaultHours(int doctorId, string startTime, string endTime, string? workDays)
        {
            int resolvedId = await ResolveDoctorIdAsync(doctorId);
            if (resolvedId <= 0)
            {
                return Json(new { success = false, message = "Doctor not found." });
            }

            if (!TimeSpan.TryParse(startTime, out var start) || !TimeSpan.TryParse(endTime, out var end))
            {
                return Json(new { success = false, message = "Please enter valid start and end times." });
            }

            if (start >= end)
            {
                return Json(new { success = false, message = "End time must be after start time." });
            }

            if (string.IsNullOrWhiteSpace(workDays) || !WorkDaysPattern.IsMatch(workDays))
            {
                return Json(new { success = false, message = "Select at least one working day." });
            }

            var doctor = await LoadDoctorAsync(resolvedId);
            if (doctor == null)
            {
                return Json(new { success = false, message = "Doctor not found." });
            }

            doctor.WorkStartTime = start;
            doctor.WorkEndTime = end;
            doctor.WorkDays = workDays;

            var response = await _httpClient.PutAsJsonAsync($"api/doctors/{resolvedId}", doctor);
            return Json(new { success = response.IsSuccessStatusCode, message = response.IsSuccessStatusCode ? "Saved." : "The schedule could not be saved." });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddException(int doctorId, DateTime workDate, bool isDayOff, string? startTime, string? endTime)
        {
            int resolvedId = await ResolveDoctorIdAsync(doctorId);
            if (resolvedId <= 0)
            {
                return Json(new { success = false, message = "Doctor not found." });
            }

            if (workDate.Date < DateTime.Today)
            {
                return Json(new { success = false, message = "The date cannot be in the past." });
            }

            TimeSpan? start = null;
            TimeSpan? end = null;

            if (!isDayOff)
            {
                if (!TimeSpan.TryParse(startTime, out var parsedStart) || !TimeSpan.TryParse(endTime, out var parsedEnd))
                {
                    return Json(new { success = false, message = "Please enter valid start and end times." });
                }

                if (parsedStart >= parsedEnd)
                {
                    return Json(new { success = false, message = "End time must be after start time." });
                }

                start = parsedStart;
                end = parsedEnd;
            }

            var entry = new DoctorWorkingHours
            {
                DoctorId = resolvedId,
                WorkDate = workDate.Date,
                IsDayOff = isDayOff,
                StartTime = start,
                EndTime = end
            };

            bool success = await _workingHoursRepository.UpsertAsync(entry);
            return Json(new { success, message = success ? "Schedule entry saved." : "The entry could not be saved." });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveException(int doctorId, DateTime workDate)
        {
            int resolvedId = await ResolveDoctorIdAsync(doctorId);
            if (resolvedId <= 0)
            {
                return Json(new { success = false, message = "Doctor not found." });
            }

            bool success = await _workingHoursRepository.DeleteAsync(resolvedId, workDate);
            return Json(new { success, message = success ? "Entry removed." : "The entry could not be removed." });
        }

        [HttpGet]
        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> Deleted(int doctorId)
        {
            if (doctorId <= 0)
            {
                return RedirectToAction(nameof(Index));
            }

            var doctor = await LoadDoctorAsync(doctorId);
            ViewBag.DoctorId = doctorId;
            ViewBag.DoctorName = doctor != null ? $"Dr. {doctor.FullName}" : $"Doctor #{doctorId}";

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
                TempData["Success"] = "Schedule entry restored.";
            else
                TempData["Error"] = "The schedule entry could not be restored.";

            return RedirectToAction(nameof(Deleted), new { doctorId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> PermanentDelete(int id, int doctorId)
        {
            bool success = await _workingHoursRepository.PermanentDeleteAsync(id);

            if (success)
                TempData["Success"] = "Schedule entry permanently deleted.";
            else
                TempData["Error"] = "The schedule entry could not be permanently deleted.";

            return RedirectToAction(nameof(Deleted), new { doctorId });
        }
    }
}