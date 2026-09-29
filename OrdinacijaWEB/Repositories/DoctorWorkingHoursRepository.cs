using Microsoft.Extensions.Configuration;
using OrdinacijaWEB.Models;
using System.Net.Http.Json;
using System.Text.Json;

namespace OrdinacijaWEB.Repositories
{
    public class DoctorWorkingHoursRepository : IDoctorWorkingHoursRepository
    {
        private readonly HttpClient _httpClient;
        private readonly JsonSerializerOptions _jsonOptions;

        public DoctorWorkingHoursRepository(HttpClient httpClient, IConfiguration configuration)
        {
            _httpClient = httpClient;
            var baseUrl = configuration["ApiSettings:BaseUrl"] ?? "http://localhost:5110/";
            _httpClient.BaseAddress = new Uri(baseUrl);

            _jsonOptions = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            };
        }

        public async Task<List<DoctorWorkingHours>> GetByDoctorAndRangeAsync(int doctorId, DateTime fromDate, DateTime toDate)
        {
            try
            {
                var url = $"api/doctorworkinghours?doctorId={doctorId}&fromDate={fromDate:yyyy-MM-dd}&toDate={toDate:yyyy-MM-dd}";
                return await _httpClient.GetFromJsonAsync<List<DoctorWorkingHours>>(url, _jsonOptions) ?? new List<DoctorWorkingHours>();
            }
            catch
            {
                return new List<DoctorWorkingHours>();
            }
        }

        public async Task<bool> UpsertAsync(DoctorWorkingHours entry)
        {
            try
            {
                var response = await _httpClient.PostAsJsonAsync("api/doctorworkinghours", entry);
                return response.IsSuccessStatusCode;
            }
            catch
            {
                return false;
            }
        }

        public async Task<bool> DeleteAsync(int doctorId, DateTime date)
        {
            try
            {
                var response = await _httpClient.DeleteAsync($"api/doctorworkinghours?doctorId={doctorId}&date={date:yyyy-MM-dd}");
                return response.IsSuccessStatusCode;
            }
            catch
            {
                return false;
            }
        }
        public async Task<List<DoctorWorkingHours>> GetDeletedAsync(int doctorId)
        {
            try
            {
                return await _httpClient.GetFromJsonAsync<List<DoctorWorkingHours>>($"api/doctorworkinghours/deleted?doctorId={doctorId}", _jsonOptions)
                       ?? new List<DoctorWorkingHours>();
            }
            catch
            {
                return new List<DoctorWorkingHours>();
            }
        }

        public async Task<bool> RestoreAsync(int id)
        {
            try
            {
                var response = await _httpClient.PostAsync($"api/doctorworkinghours/{id}/restore", null);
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
                var response = await _httpClient.DeleteAsync($"api/doctorworkinghours/{id}/permanent");
                return response.IsSuccessStatusCode;
            }
            catch
            {
                return false;
            }
        }
    }
}