using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Net.Http.Json;
using OrdinacijaWEB.Models;

namespace OrdinacijaWEB.Controllers
{
    [Authorize(Roles = "Doctor,Administrator")]
    public class DoctorsController : Controller
    {
        private readonly HttpClient _httpClient;

        public DoctorsController(IHttpClientFactory httpClientFactory)
        {
            _httpClient = httpClientFactory.CreateClient("OrdinacijaAPI");
        }

        public async Task<IActionResult> Index()
        {
            var doctors = await _httpClient.GetFromJsonAsync<List<Doctor>>("api/doctors");
            return View(doctors ?? new List<Doctor>());
        }

        public async Task<IActionResult> Details(int id)
        {
            var doctor = await _httpClient.GetFromJsonAsync<Doctor>($"api/doctors/{id}");
            if (doctor == null) return NotFound();

            return View(doctor);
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
    }
}