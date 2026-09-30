using OrdinacijaWEB.Models;
using System.Net.Http.Json;
using System.Text.Json;

namespace OrdinacijaWEB.Repositories
{
    public class ReviewRepository : IReviewRepository
    {
        private readonly HttpClient _httpClient;

        public ReviewRepository(HttpClient httpClient, IConfiguration configuration)
        {
            _httpClient = httpClient;
            var baseUrl = configuration["ApiSettings:BaseUrl"] ?? "http://localhost:5110/";
            _httpClient.BaseAddress = new Uri(baseUrl);
        }

        public async Task<(bool Success, string Message)> CreateAsync(ReviewCreateViewModel model)
        {
            try
            {
                var response = await _httpClient.PostAsJsonAsync("api/doctorreviews", new
                {
                    appointmentId = model.AppointmentId,
                    rating = model.Rating,
                    reviewText = model.ReviewText,
                    isAnonymous = model.IsAnonymous
                });

                if (response.IsSuccessStatusCode)
                    return (true, "Thank you! Your review has been saved.");

                string message = "Could not save your review.";
                try
                {
                    using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
                    if (doc.RootElement.TryGetProperty("message", out var m) && m.ValueKind == JsonValueKind.String)
                        message = m.GetString() ?? message;
                }
                catch { }
                return (false, message);
            }
            catch
            {
                return (false, "Could not reach the server. Please try again.");
            }
        }

        public async Task<List<DoctorReviewViewModel>> GetByDoctorAsync(int doctorId)
        {
            try
            {
                return await _httpClient.GetFromJsonAsync<List<DoctorReviewViewModel>>($"api/doctorreviews/doctor/{doctorId}")
                       ?? new List<DoctorReviewViewModel>();
            }
            catch { return new List<DoctorReviewViewModel>(); }
        }

        public async Task<DoctorRatingSummaryViewModel> GetSummaryAsync(int doctorId)
        {
            try
            {
                return await _httpClient.GetFromJsonAsync<DoctorRatingSummaryViewModel>($"api/doctorreviews/doctor/{doctorId}/summary")
                       ?? new DoctorRatingSummaryViewModel { DoctorId = doctorId };
            }
            catch { return new DoctorRatingSummaryViewModel { DoctorId = doctorId }; }
        }

        public async Task<Dictionary<int, DoctorRatingSummaryViewModel>> GetAllSummariesAsync()
        {
            try
            {
                var list = await _httpClient.GetFromJsonAsync<List<DoctorRatingSummaryViewModel>>("api/doctorreviews/summaries")
                           ?? new List<DoctorRatingSummaryViewModel>();
                return list.ToDictionary(s => s.DoctorId);
            }
            catch { return new Dictionary<int, DoctorRatingSummaryViewModel>(); }
        }

        public async Task<HashSet<int>> GetReviewedAppointmentIdsAsync(int patientId)
        {
            try
            {
                var ids = await _httpClient.GetFromJsonAsync<List<int>>($"api/doctorreviews/patient/{patientId}/appointments");
                return ids?.ToHashSet() ?? new HashSet<int>();
            }
            catch { return new HashSet<int>(); }
        }

        public async Task<bool> SoftDeleteAsync(int id)
        {
            try
            {
                var response = await _httpClient.DeleteAsync($"api/doctorreviews/{id}");
                return response.IsSuccessStatusCode;
            }
            catch { return false; }
        }
    }
}