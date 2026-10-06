using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Net.Http.Json;
using OrdinacijaWEB.Models;
using OrdinacijaWEB.Repositories;
using OrdinacijaWEB.Utils;

namespace OrdinacijaWEB.Controllers
{
    [Authorize]
    public class DoctorsController : Controller
    {
        private readonly HttpClient _httpClient;
        private readonly IReviewRepository _reviewRepository;

        public DoctorsController(IHttpClientFactory httpClientFactory, IReviewRepository reviewRepository)
        {
            _httpClient = httpClientFactory.CreateClient("OrdinacijaAPI");
            _reviewRepository = reviewRepository;
        }

        [Authorize(Roles = "Patient,Administrator")]
        public async Task<IActionResult> Index(string? search, string sort = "name", bool desc = false, int page = 1, int pageSize = 10)
        {
            pageSize = pageSize is 10 or 25 or 50 ? pageSize : 10;
            var url = $"api/doctors/paged?search={Uri.EscapeDataString(search ?? string.Empty)}&sort={Uri.EscapeDataString(sort)}&desc={desc.ToString().ToLowerInvariant()}&page={Math.Max(page, 1)}&pageSize={pageSize}";
            var result = await _httpClient.GetFromJsonAsync<PagedResult<Doctor>>(url) ?? new PagedResult<Doctor>();
            ViewBag.Search = search;
            ViewBag.Sort = sort;
            ViewBag.Desc = desc;
            return View(result);
        }

        public async Task<IActionResult> Details(int id)
        {
            if (User.IsInRole("Doctor") && !await IsOwnProfileAsync(id))
            {
                return Forbid();
            }

            var doctor = await _httpClient.GetFromJsonAsync<Doctor>($"api/doctors/{id}");
            if (doctor == null) return NotFound();

            ViewBag.Summary = await _reviewRepository.GetSummaryAsync(id);
            ViewBag.Reviews = await _reviewRepository.GetByDoctorAsync(id);

            return View(doctor);
        }

        private async Task<bool> IsOwnProfileAsync(int doctorId)
        {
            if (int.TryParse(User.FindFirst("DoctorId")?.Value, out int claimId))
            {
                return claimId == doctorId;
            }

            var doctors = await _httpClient.GetFromJsonAsync<List<Doctor>>("api/doctors") ?? new List<Doctor>();
            var match = DoctorMatcher.FindByUsername(doctors, User.Identity?.Name);
            return match != null && match.Id == doctorId;
        }

        [Authorize(Roles = "Administrator")]
        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> Create(Doctor doctor)
        {
            if (doctor.WorkEndTime <= doctor.WorkStartTime)
            {
                ModelState.AddModelError(nameof(doctor.WorkEndTime), "Work end time must be after work start time.");
            }

            if (!ModelState.IsValid) return View(doctor);

            var response = await _httpClient.PostAsJsonAsync("api/doctors", doctor);
            if (response.IsSuccessStatusCode) return RedirectToAction(nameof(Index));

            ModelState.AddModelError(string.Empty, "Error adding doctor.");
            return View(doctor);
        }

        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> Edit(int id)
        {
            var doctor = await _httpClient.GetFromJsonAsync<Doctor>($"api/doctors/{id}");
            if (doctor == null) return NotFound();

            return View(doctor);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> Edit(int id, Doctor doctor)
        {
            if (doctor.WorkEndTime <= doctor.WorkStartTime)
            {
                ModelState.AddModelError(nameof(doctor.WorkEndTime), "Work end time must be after work start time.");
            }

            if (!ModelState.IsValid) return View(doctor);

            doctor.Id = id;
            var response = await _httpClient.PutAsJsonAsync($"api/doctors/{id}", doctor);
            if (response.IsSuccessStatusCode) return RedirectToAction(nameof(Index));

            ModelState.AddModelError(string.Empty, "Error updating doctor.");
            return View(doctor);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> Delete(int id)
        {
            await _httpClient.DeleteAsync($"api/doctors/{id}");
            return RedirectToAction(nameof(Index));
        }

        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> Deleted()
        {
            var doctors = await _httpClient.GetFromJsonAsync<List<Doctor>>("api/doctors/deleted");
            return View(doctors ?? new List<Doctor>());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> Restore(int id)
        {
            var response = await _httpClient.PostAsync($"api/doctors/{id}/restore", null);
            if (!response.IsSuccessStatusCode)
                TempData["Error"] = "Error restoring doctor.";
            else
                TempData["Success"] = "Doctor restored successfully.";
            return RedirectToAction(nameof(Deleted));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> PermanentDelete(int id)
        {
            var response = await _httpClient.DeleteAsync($"api/doctors/{id}/permanent");
            if (response.IsSuccessStatusCode)
                TempData["Success"] = "Doctor permanently deleted.";
            else
                TempData["Error"] = "Error permanently deleting doctor.";
            return RedirectToAction(nameof(Deleted));
        }
    }
}