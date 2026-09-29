using OrdinacijaWEB.Models;
using System.Net.Http.Json;

namespace OrdinacijaWEB.Repositories
{
    public class NotificationRepository : INotificationRepository
    {
        private readonly HttpClient _httpClient;

        public NotificationRepository(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public async Task<List<NotificationViewModel>> GetForPatientAsync(int patientId)
        {
            try
            {
                var result = await _httpClient.GetFromJsonAsync<List<NotificationViewModel>>(
                    $"api/notifications?patientId={patientId}");
                return result ?? new List<NotificationViewModel>();
            }
            catch
            {
                return new List<NotificationViewModel>();
            }
        }

        public async Task<List<NotificationViewModel>> GetForDoctorAsync(int doctorId)
        {
            try
            {
                var result = await _httpClient.GetFromJsonAsync<List<NotificationViewModel>>(
                    $"api/notifications?doctorId={doctorId}");
                return result ?? new List<NotificationViewModel>();
            }
            catch
            {
                return new List<NotificationViewModel>();
            }
        }

        public async Task<List<NotificationViewModel>> GetForUserAsync(int userId)
        {
            try
            {
                var result = await _httpClient.GetFromJsonAsync<List<NotificationViewModel>>(
                    $"api/notifications?userId={userId}");
                return result ?? new List<NotificationViewModel>();
            }
            catch
            {
                return new List<NotificationViewModel>();
            }
        }

        public async Task<int> GetUnreadCountAsync(int? userId, int? patientId, int? doctorId)
        {
            try
            {
                var query = BuildQuery(userId, patientId, doctorId);
                var result = await _httpClient.GetFromJsonAsync<int>($"api/notifications/unread-count{query}");
                return result;
            }
            catch
            {
                return 0;
            }
        }

        public async Task<bool> MarkAsReadAsync(int id)
        {
            try
            {
                var response = await _httpClient.PutAsync($"api/notifications/{id}/mark-read", null);
                return response.IsSuccessStatusCode;
            }
            catch
            {
                return false;
            }
        }

        public async Task<bool> MarkAllAsReadAsync(int? userId, int? patientId, int? doctorId)
        {
            try
            {
                var query = BuildQuery(userId, patientId, doctorId);
                var response = await _httpClient.PutAsync($"api/notifications/mark-all-read{query}", null);
                return response.IsSuccessStatusCode;
            }
            catch
            {
                return false;
            }
        }

        private static string BuildQuery(int? userId, int? patientId, int? doctorId)
        {
            var parts = new List<string>();
            if (userId.HasValue) parts.Add($"userId={userId.Value}");
            if (patientId.HasValue) parts.Add($"patientId={patientId.Value}");
            if (doctorId.HasValue) parts.Add($"doctorId={doctorId.Value}");
            return parts.Count > 0 ? "?" + string.Join("&", parts) : string.Empty;
        }
        public async Task<List<NotificationViewModel>> GetDeletedAsync()
        {
            try
            {
                var result = await _httpClient.GetFromJsonAsync<List<NotificationViewModel>>("api/notifications/deleted");
                return result ?? new List<NotificationViewModel>();
            }
            catch
            {
                return new List<NotificationViewModel>();
            }
        }

        public async Task<bool> SoftDeleteAsync(int id)
        {
            try
            {
                var response = await _httpClient.DeleteAsync($"api/notifications/{id}");
                return response.IsSuccessStatusCode;
            }
            catch
            {
                return false;
            }
        }

        public async Task<bool> RestoreAsync(int id)
        {
            try
            {
                var response = await _httpClient.PostAsync($"api/notifications/{id}/restore", null);
                return response.IsSuccessStatusCode;
            }
            catch
            {
                return false;
            }
        }

        public async Task<bool> PermanentDeleteAsync(int id)
        {
            try
            {
                var response = await _httpClient.DeleteAsync($"api/notifications/{id}/permanent");
                return response.IsSuccessStatusCode;
            }
            catch
            {
                return false;
            }
        }
    }
}