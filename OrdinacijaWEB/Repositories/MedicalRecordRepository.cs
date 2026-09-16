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
    }
}