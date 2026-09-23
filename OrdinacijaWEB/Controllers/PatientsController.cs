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

        public async Task<IActionResult> Index()
        {
            var patients = await _httpClient.GetFromJsonAsync<List<Patient>>("api/patients");
            return View(patients ?? new List<Patient>());
        }

        public async Task<IActionResult> Details(int id)
        {
            // 1. Податоци за пациентот
            var patient = await _httpClient.GetFromJsonAsync<Patient>($"api/patients/{id}");
            if (patient == null) return NotFound();

            // 2. Историја на медицински прегледи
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

        [HttpGet]
        public async Task<IActionResult> CheckEmbg(string embg, int? excludeId)
        {
            var url = $"api/patients/check-embg?embg={Uri.EscapeDataString(embg)}" + (excludeId.HasValue ? $"&excludeId={excludeId}" : "");
            var response = await _httpClient.GetFromJsonAsync<Dictionary<string, bool>>(url);
            return Json(new { exists = response != null && response["exists"] });
        }
    }
}