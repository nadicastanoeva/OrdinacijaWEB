using Microsoft.Extensions.Configuration;
using OrdinacijaWEB.Models;
using System.Net.Http.Json;

namespace OrdinacijaWEB.Repositories
{
    public class MedicalRecordRepository : IMedicalRecordRepository
    {
        private readonly HttpClient _httpClient;

        public MedicalRecordRepository(HttpClient httpClient, IConfiguration configuration)
        {
            _httpClient = httpClient;
            var baseUrl = configuration["ApiSettings:BaseUrl"] ?? "http://localhost:5110/";
            _httpClient.BaseAddress = new Uri(baseUrl);
        }

        public async Task<MedicalRecordViewModel?> GetByIdAsync(int id)
        {
            try
            {
                return await _httpClient.GetFromJsonAsync<MedicalRecordViewModel>($"api/medicalrecord/{id}");
            }
            catch
            {
                return null;
            }
        }

        public async Task<MedicalRecordViewModel?> GetByAppointmentIdAsync(int appointmentId)
        {
            try
            {
                return await _httpClient.GetFromJsonAsync<MedicalRecordViewModel>($"api/medicalrecord/appointment/{appointmentId}");
            }
            catch
            {
                return null;
            }
        }

        public async Task<bool> AddAsync(MedicalRecordViewModel model)
        {
            try
            {
                var response = await _httpClient.PostAsJsonAsync("api/medicalrecord", model);
                return response.IsSuccessStatusCode;
            }
            catch
            {
                return false;
            }
        }

        public async Task<List<MedicalRecordViewModel>> GetDeletedAsync()
        {
            try
            {
                return await _httpClient.GetFromJsonAsync<List<MedicalRecordViewModel>>("api/medicalrecord/deleted")
                       ?? new List<MedicalRecordViewModel>();
            }
            catch
            {
                return new List<MedicalRecordViewModel>();
            }
        }

        public async Task<bool> SoftDeleteAsync(int id)
        {
            try
            {
                var response = await _httpClient.DeleteAsync($"api/medicalrecord/{id}");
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
                var response = await _httpClient.PostAsync($"api/medicalrecord/{id}/restore", null);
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
                var response = await _httpClient.DeleteAsync($"api/medicalrecord/{id}/permanent");
                return response.IsSuccessStatusCode;
            }
            catch
            {
                return false;
            }
        }
    }
}