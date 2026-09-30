using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Net.Http.Json;
using OrdinacijaWEB.Models;

namespace OrdinacijaWEB.Controllers
{
    [Authorize(Roles = "Administrator, Doctor")]
    public class PatientsController : Controller
    {
        private readonly HttpClient _httpClient;

        public PatientsController(IHttpClientFactory httpClientFactory)
        {
            _httpClient = httpClientFactory.CreateClient("OrdinacijaAPI");
        }

        public async Task<IActionResult> Index(string? search, string sort = "name", bool desc = false, int page = 1, int pageSize = 10)
        {
            pageSize = pageSize is 10 or 25 or 50 ? pageSize : 10;
            var url = $"api/patients/paged?search={Uri.EscapeDataString(search ?? string.Empty)}&sort={Uri.EscapeDataString(sort)}&desc={desc.ToString().ToLowerInvariant()}&page={Math.Max(page, 1)}&pageSize={pageSize}";
            var result = await _httpClient.GetFromJsonAsync<PagedResult<Patient>>(url) ?? new PagedResult<Patient>();
            ViewBag.Search = search;
            ViewBag.Sort = sort;
            ViewBag.Desc = desc;
            return View(result);
        }

        public async Task<IActionResult> Details(int id)
        {
            var patient = await _httpClient.GetFromJsonAsync<Patient>($"api/patients/{id}");
            if (patient == null) return NotFound();

            var recordsResponse = await _httpClient.GetAsync($"api/MedicalRecord/patient/{id}");
            if (recordsResponse.IsSuccessStatusCode)
            {
                ViewBag.MedicalRecords = await recordsResponse.Content.ReadFromJsonAsync<List<MedicalRecordViewModel>>();
            }
            else
            {
                ViewBag.MedicalRecords = new List<MedicalRecordViewModel>();
            }

            return View(patient);
        }

        [Authorize(Roles = "Administrator")]
        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> Create(Patient patient)
        {
            if (!ModelState.IsValid) return View(patient);

            var response = await _httpClient.PostAsJsonAsync("api/patients", patient);
            if (response.IsSuccessStatusCode) return RedirectToAction(nameof(Index));

            if (response.StatusCode == System.Net.HttpStatusCode.BadRequest)
            {
                ModelState.AddModelError(nameof(Patient.EMBG), "A patient with this EMBG already exists.");
                return View(patient);
            }

            ModelState.AddModelError(string.Empty, "Error adding patient.");
            return View(patient);
        }

        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> Edit(int id)
        {
            var patient = await _httpClient.GetFromJsonAsync<Patient>($"api/patients/{id}");
            if (patient == null) return NotFound();

            return View(patient);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> Edit(int id, Patient patient)
        {
            if (!ModelState.IsValid) return View(patient);

            patient.Id = id;
            var response = await _httpClient.PutAsJsonAsync($"api/patients/{id}", patient);
            if (response.IsSuccessStatusCode) return RedirectToAction(nameof(Index));

            ModelState.AddModelError(string.Empty, "Error updating patient.");
            return View(patient);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> Delete(int id)
        {
            await _httpClient.DeleteAsync($"api/patients/{id}");
            return RedirectToAction(nameof(Index));
        }

        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> Deleted()
        {
            var patients = await _httpClient.GetFromJsonAsync<List<Patient>>("api/patients/deleted");
            return View(patients ?? new List<Patient>());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> Restore(int id)
        {
            var response = await _httpClient.PostAsync($"api/patients/{id}/restore", null);
            if (response.StatusCode == System.Net.HttpStatusCode.Conflict)
                TempData["Error"] = "Cannot restore: an active patient with the same EMBG already exists.";
            else if (!response.IsSuccessStatusCode)
                TempData["Error"] = "Error restoring patient.";
            else
                TempData["Success"] = "Patient restored successfully.";
            return RedirectToAction(nameof(Deleted));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> PermanentDelete(int id)
        {
            var response = await _httpClient.DeleteAsync($"api/patients/{id}/permanent");
            if (response.IsSuccessStatusCode)
                TempData["Success"] = "Patient permanently deleted.";
            else
                TempData["Error"] = "Error permanently deleting patient.";
            return RedirectToAction(nameof(Deleted));
        }

        [HttpGet]
        public async Task<IActionResult> CheckEmbg(string embg, int? excludeId)
        {
            var url = $"api/patients/check-embg?embg={Uri.EscapeDataString(embg)}" + (excludeId.HasValue ? $"&excludeId={excludeId}" : "");
            var response = await _httpClient.GetFromJsonAsync<Dictionary<string, bool>>(url);
            return Json(new { exists = response != null && response["exists"] });
        }
    }
}