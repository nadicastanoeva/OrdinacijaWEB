using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using OrdinacijaWEB.Models;

namespace OrdinacijaWeb.Repositories
{
    public class AppointmentRepository : IAppointmentRepository
    {
        private readonly HttpClient _httpClient;
        private readonly JsonSerializerOptions _jsonOptions;

        public AppointmentRepository(HttpClient httpClient, IConfiguration configuration)
        {
            _httpClient = httpClient;
            var baseUrl = configuration["ApiSettings:BaseUrl"] ?? "http://localhost:5110/";
            _httpClient.BaseAddress = new Uri(baseUrl);

            _jsonOptions = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            };
        }

        public async Task<IEnumerable<AppointmentViewModel>> GetFilteredAppointmentsAsync(AppointmentFilterModel filter)
        {
            try
            {
                // 1. Ги земаме сите термини од API-то
                var appointments = await _httpClient.GetFromJsonAsync<IEnumerable<AppointmentViewModel>>("api/appointments", _jsonOptions)
                                   ?? new List<AppointmentViewModel>();

                // 2. Ги земаме докторите и пациентите за пополнување на имињата
                var doctors = await GetDoctorsAsync();
                var doctorDict = doctors.ToDictionary(d => d.Id, d => d);

                var patients = await GetPatientsAsync();
                var patientDict = patients.ToDictionary(p => p.Id, p => p);

                foreach (var app in appointments)
                {
                    // Пополнување име на доктор и специјалност
                    if (doctorDict.TryGetValue(app.DoctorId, out var doc))
                    {
                        if (string.IsNullOrWhiteSpace(app.DoctorName))
                        {
                            app.DoctorName = !string.IsNullOrEmpty(doc.FirstName)
                                ? $"{doc.FirstName} {doc.LastName}"
                                : doc.FullName ?? $"Doctor #{doc.Id}";
                        }

                        if (string.IsNullOrWhiteSpace(app.Specialty))
                        {
                            app.Specialty = doc.Specialty ?? "General";
                        }
                    }

                    // Пополнување име на пациент
                    if (patientDict.TryGetValue(app.PatientId, out var pat))
                    {
                        if (string.IsNullOrWhiteSpace(app.PatientName))
                        {
                            app.PatientName = !string.IsNullOrEmpty(pat.FirstName)
                                ? $"{pat.FirstName} {pat.LastName}"
                                : pat.FullName ?? $"Patient #{pat.Id}";
                        }
                    }
                    else if (string.IsNullOrWhiteSpace(app.PatientName))
                    {
                        app.PatientName = app.PatientId > 0 ? $"Patient #{app.PatientId}" : "N/A";
                    }
                }

                var query = appointments.AsQueryable();

                // 3. Филтрирање
                if (filter.DoctorId.HasValue && filter.DoctorId.Value > 0)
                {
                    query = query.Where(a => a.DoctorId == filter.DoctorId.Value);
                }

                if (!string.IsNullOrWhiteSpace(filter.Specialty))
                {
                    query = query.Where(a => a.Specialty != null &&
                                             a.Specialty.Equals(filter.Specialty, StringComparison.OrdinalIgnoreCase));
                }

                if (!string.IsNullOrWhiteSpace(filter.Status))
                {
                    query = query.Where(a => a.Status != null &&
                                             a.Status.Equals(filter.Status, StringComparison.OrdinalIgnoreCase));
                }

                if (filter.FromDate.HasValue)
                {
                    query = query.Where(a => a.AppointmentDate.Date >= filter.FromDate.Value.Date);
                }

                if (filter.ToDate.HasValue)
                {
                    query = query.Where(a => a.AppointmentDate.Date <= filter.ToDate.Value.Date);
                }

                if (!string.IsNullOrWhiteSpace(filter.SearchTerm))
                {
                    var term = filter.SearchTerm.Trim().ToLower();
                    query = query.Where(a => (a.PatientName != null && a.PatientName.ToLower().Contains(term)) ||
                                             (a.DoctorName != null && a.DoctorName.ToLower().Contains(term)) ||
                                             (a.Specialty != null && a.Specialty.ToLower().Contains(term)) ||
                                             (a.Status != null && a.Status.ToLower().Contains(term)));
                }

                return query.ToList();
            }
            catch
            {
                return new List<AppointmentViewModel>();
            }
        }

        public async Task<IEnumerable<Patient>> GetPatientsAsync()
        {
            try
            {
                return await _httpClient.GetFromJsonAsync<IEnumerable<Patient>>("api/patients", _jsonOptions)
                       ?? new List<Patient>();
            }
            catch
            {
                return new List<Patient>();
            }
        }

        public async Task<bool> CreateAsync(AppointmentCreateViewModel model)
        {
            try
            {
                var response = await _httpClient.PostAsJsonAsync("api/appointments", model);
                return response.IsSuccessStatusCode;
            }
            catch
            {
                return false;
            }
        }

        public async Task<bool> DeleteAsync(int id)
        {
            try
            {
                var response = await _httpClient.DeleteAsync($"api/appointments/{id}");
                return response.IsSuccessStatusCode;
            }
            catch
            {
                return false;
            }
        }

        public async Task<IEnumerable<Doctor>> GetDoctorsAsync()
        {
            try
            {
                return await _httpClient.GetFromJsonAsync<IEnumerable<Doctor>>("api/doctors", _jsonOptions)
                       ?? new List<Doctor>();
            }
            catch
            {
                return new List<Doctor>();
            }
        }

        public async Task<IEnumerable<string>> GetSpecialtiesAsync()
        {
            var doctors = await GetDoctorsAsync();
            var specialties = doctors.Select(d => d.Specialty)
                                     .Where(s => !string.IsNullOrWhiteSpace(s))
                                     .Distinct()
                                     .ToList();

            if (!specialties.Any())
            {
                specialties = new List<string> { "General", "Cardiology", "Dermatology", "Neurology" };
            }

            return specialties;
        }
    }
}