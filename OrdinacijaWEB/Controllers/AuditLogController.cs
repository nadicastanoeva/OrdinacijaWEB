using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrdinacijaWEB.Models;

namespace OrdinacijaWEB.Controllers
{
    [Authorize(Roles = "Administrator")]
    public class AuditLogController : Controller
    {
        private readonly HttpClient _httpClient;

        public AuditLogController(IHttpClientFactory httpClientFactory)
        {
            _httpClient = httpClientFactory.CreateClient("OrdinacijaAPI");
        }

        [HttpGet]
        public async Task<IActionResult> Index(AuditLogViewModel filter, CancellationToken ct)
        {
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
    }
}