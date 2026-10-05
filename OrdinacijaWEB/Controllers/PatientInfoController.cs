using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrdinacijaWEB.Helpers;
using OrdinacijaWEB.Models;

namespace OrdinacijaWEB.Controllers
{
    [Authorize(Roles = "Administrator, Doctor")]
    public class PatientInfoController : Controller
    {
        private readonly HttpClient _httpClient;

        public PatientInfoController(IHttpClientFactory httpClientFactory)
        {
            _httpClient = httpClientFactory.CreateClient("OrdinacijaAPI");
        }

        [HttpGet]
        public async Task<IActionResult> Get(int id)
        {
            var response = await _httpClient.GetAsync($"api/patients/{id}");
            if (!response.IsSuccessStatusCode) return NotFound();

            var patient = await response.Content.ReadFromJsonAsync<Patient>();
            if (patient == null) return NotFound();

            bool hasAccount = false;
            string? username = null;

            try
            {
                var accountResponse = await _httpClient.GetAsync($"api/patients/{id}/account");
                if (accountResponse.IsSuccessStatusCode)
                {
                    using var doc = JsonDocument.Parse(await accountResponse.Content.ReadAsStringAsync());
                    var root = doc.RootElement;
                    hasAccount = root.TryGetProperty("hasAccount", out var h) && h.GetBoolean();
                    if (hasAccount && root.TryGetProperty("username", out var u))
                        username = u.GetString();
                }
            }
            catch
            {
                // ako akaunt-podatokot ne moze da se zeme, prikazi gi ostanatite podatoci
            }

            return Json(new
            {
                fullName = patient.FullName,
                embg = patient.EMBG,
                phone = patient.Phone,
                email = patient.Email,
                age = EmbgHelper.Age(patient.EMBG),
                gender = EmbgHelper.Gender(patient.EMBG),
                hasAccount,
                username
            });
        }
    }
}