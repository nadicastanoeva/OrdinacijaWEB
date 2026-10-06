using System.Net;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrdinacijaWEB.Models;

namespace OrdinacijaWEB.Controllers
{
    [Authorize(Roles = "Administrator")]
    public class AuditLogController : Controller
    {
        private static readonly Dictionary<string, string> ApiPaths = new(StringComparer.OrdinalIgnoreCase)
        {
            ["Patients"] = "api/patients",
            ["Doctors"] = "api/doctors",
            ["Appointments"] = "api/appointments",
            ["MedicalRecord"] = "api/medicalrecord",
            ["Notifications"] = "api/notifications",
            ["DoctorWorkingHours"] = "api/doctorworkinghours"
        };

        private readonly HttpClient _httpClient;

        public AuditLogController(IHttpClientFactory httpClientFactory)
        {
            _httpClient = httpClientFactory.CreateClient("OrdinacijaAPI");
        }

        [HttpGet]
        public async Task<IActionResult> Index(AuditLogViewModel filter, CancellationToken ct)
        {
            bool hasAnyFilter = Request.Query.ContainsKey("From") || Request.Query.ContainsKey("To")
                || Request.Query.ContainsKey("Entity") || Request.Query.ContainsKey("ActionType")
                || Request.Query.ContainsKey("Username") || Request.Query.ContainsKey("Page");
            if (!hasAnyFilter)
            {
                filter.From = DateTime.Today;
                filter.To = DateTime.Today;
            }

            filter.Page = Math.Max(filter.Page, 1);
            filter.PageSize = filter.PageSize is < 5 or > 200 ? 25 : filter.PageSize;

            var qs = new List<string> { $"page={filter.Page}", $"pageSize={filter.PageSize}" };
            if (!string.IsNullOrWhiteSpace(filter.Entity)) qs.Add("entity=" + Uri.EscapeDataString(filter.Entity));
            if (!string.IsNullOrWhiteSpace(filter.ActionType)) qs.Add("action=" + Uri.EscapeDataString(filter.ActionType));
            if (!string.IsNullOrWhiteSpace(filter.Username)) qs.Add("username=" + Uri.EscapeDataString(filter.Username));
            if (filter.From.HasValue) qs.Add("from=" + filter.From.Value.ToString("yyyy-MM-dd"));
            if (filter.To.HasValue) qs.Add("to=" + filter.To.Value.ToString("yyyy-MM-dd"));

            try
            {
                var resp = await _httpClient.GetAsync("api/auditlog?" + string.Join("&", qs), ct);
                if (resp.IsSuccessStatusCode)
                {
                    var opts = new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                    filter.Result = await resp.Content.ReadFromJsonAsync<AuditLogPageDto>(opts, ct) ?? new AuditLogPageDto();
                }
                else
                {
                    filter.Error = $"The API returned {(int)resp.StatusCode}. Make sure the AUDIT_LOG table exists.";
                }
            }
            catch (HttpRequestException)
            {
                filter.Error = "Could not reach the clinic server.";
            }
            return View(filter);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Restore(string entity, string id, string? returnUrl)
        {
            if (!ApiPaths.TryGetValue(entity, out var path)) return BadRequest();

            var response = await _httpClient.PostAsync($"{path}/{Uri.EscapeDataString(id)}/restore", null);
            if (response.IsSuccessStatusCode)
                TempData["Success"] = $"{entity} record {id} restored.";
            else if (response.StatusCode == HttpStatusCode.Conflict)
                TempData["Error"] = $"Cannot restore {entity} record {id}: it conflicts with an existing record.";
            else
                TempData["Error"] = $"Could not restore {entity} record {id}.";

            return Back(returnUrl);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PermanentDelete(string entity, string id, string? returnUrl)
        {
            if (!ApiPaths.TryGetValue(entity, out var path)) return BadRequest();

            var response = await _httpClient.DeleteAsync($"{path}/{Uri.EscapeDataString(id)}/permanent");
            if (response.IsSuccessStatusCode)
                TempData["Success"] = $"{entity} record {id} permanently deleted.";
            else
                TempData["Error"] = $"Could not permanently delete {entity} record {id}.";

            return Back(returnUrl);
        }

        private IActionResult Back(string? returnUrl) =>
            !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)
                ? LocalRedirect(returnUrl)
                : RedirectToAction(nameof(Index));
    }
}