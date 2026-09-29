using System.Diagnostics;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using OrdinacijaWEB.Models;

namespace OrdinacijaWEB.Repositories
{
    public class AppointmentRepository : IAppointmentRepository
    {
        private readonly HttpClient _httpClient;
        private readonly JsonSerializerOptions _jsonOptions;
        private readonly ILogger<AppointmentRepository> _logger;

        public AppointmentRepository(HttpClient httpClient, IConfiguration configuration, ILogger<AppointmentRepository> logger)
        {
            _httpClient = httpClient;
            _logger = logger;
            var baseUrl = configuration["ApiSettings:BaseUrl"] ?? "http://localhost:5110/";
            _httpClient.BaseAddress = new Uri(baseUrl);

            _jsonOptions = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            };
        }

        private async Task<List<AppointmentViewModel>> GetFilteredQueryAsync(AppointmentFilterModel filter)
        {
            var appointments = await _httpClient.GetFromJsonAsync<IEnumerable<AppointmentViewModel>>("api/appointments", _jsonOptions)
                               ?? new List<AppointmentViewModel>();

            var doctors = await GetDoctorsAsync();
            var doctorDict = doctors.ToDictionary(d => d.Id, d => d);

            var patients = await GetPatientsAsync();
            var patientDict = patients.ToDictionary(p => p.Id, p => p);

            foreach (var app in appointments)
            {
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

            if (filter.DoctorId.HasValue && filter.DoctorId.Value > 0)
            {
                query = query.Where(a => a.DoctorId == filter.DoctorId.Value);
            }

            if (filter.PatientId.HasValue && filter.PatientId.Value > 0)
            {
                query = query.Where(a => a.PatientId == filter.PatientId.Value);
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

            return query
                .OrderBy(a => a.AppointmentDate)
                .ThenBy(a => a.AppointmentTime)
                .ToList();
        }

        public async Task<PagedResult<AppointmentViewModel>> GetFilteredAppointmentsAsync(AppointmentFilterModel filter)
        {
            try
            {
                var ordered = await GetFilteredQueryAsync(filter);

                int totalCount = ordered.Count;
                int scheduledCount = ordered.Count(a => a.Status == "Scheduled");
                int completedCount = ordered.Count(a => a.Status == "Completed");
                int canceledCount = ordered.Count(a => a.Status == "Canceled");
                int inProgressCount = ordered.Count(a => a.Status == "InProgress" || a.Status == "In Progress");

                int pageSize = filter.PageSize > 0 ? filter.PageSize : 10;
                int pageNumber = filter.PageNumber > 0 ? filter.PageNumber : 1;

                int totalPages = pageSize <= 0 ? 0 : (int)Math.Ceiling(totalCount / (double)pageSize);
                if (totalPages > 0 && pageNumber > totalPages)
                {
                    pageNumber = totalPages;
                }

                var pageItems = ordered
                    .Skip((pageNumber - 1) * pageSize)
                    .Take(pageSize)
                    .ToList();

                return new PagedResult<AppointmentViewModel>
                {
                    Items = pageItems,
                    PageNumber = pageNumber,
                    PageSize = pageSize,
                    TotalCount = totalCount,
                    ScheduledCount = scheduledCount,
                    CompletedCount = completedCount,
                    CanceledCount = canceledCount,
                    InProgressCount = inProgressCount
                };
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "AppointmentRepository call failed (API unreachable or returned an error).");
                return new PagedResult<AppointmentViewModel>
                {
                    Items = new List<AppointmentViewModel>(),
                    PageNumber = filter.PageNumber > 0 ? filter.PageNumber : 1,
                    PageSize = filter.PageSize > 0 ? filter.PageSize : 10,
                    TotalCount = 0
                };
            }
        }

        public async Task<List<AppointmentViewModel>> GetAllFilteredAppointmentsAsync(AppointmentFilterModel filter)
        {
            try
            {
                return await GetFilteredQueryAsync(filter);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "AppointmentRepository call failed (API unreachable or returned an error).");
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
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "AppointmentRepository call failed (API unreachable or returned an error).");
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
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "AppointmentRepository call failed (API unreachable or returned an error).");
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
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "AppointmentRepository call failed (API unreachable or returned an error).");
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
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "AppointmentRepository call failed (API unreachable or returned an error).");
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

        public async Task<bool> CreatePatientAsync(Patient patient)
        {
            try
            {
                var response = await _httpClient.PostAsJsonAsync("api/patients", patient);
                return response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "AppointmentRepository call failed (API unreachable or returned an error).");
                return false;
            }
        }

        public async Task<AppointmentViewModel?> GetByIdAsync(int id)
        {
            try
            {
                var app = await _httpClient.GetFromJsonAsync<AppointmentViewModel>($"api/appointments/{id}", _jsonOptions);
                if (app == null) return null;

                var doctors = await GetDoctorsAsync();
                var doc = doctors.FirstOrDefault(d => d.Id == app.DoctorId);
                if (doc != null)
                {
                    app.DoctorName = !string.IsNullOrEmpty(doc.FirstName)
                        ? $"{doc.FirstName} {doc.LastName}"
                        : doc.FullName ?? $"Doctor #{doc.Id}";
                    app.Specialty = doc.Specialty ?? "General";
                }

                var patients = await GetPatientsAsync();
                var pat = patients.FirstOrDefault(p => p.Id == app.PatientId);
                if (pat != null)
                {
                    app.PatientName = !string.IsNullOrEmpty(pat.FirstName)
                        ? $"{pat.FirstName} {pat.LastName}"
                        : pat.FullName ?? $"Patient #{pat.Id}";
                }

                return app;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "AppointmentRepository call failed (API unreachable or returned an error).");
                return null;
            }
        }

        public async Task<bool> UpdateAsync(AppointmentViewModel model)
        {
            try
            {
                var response = await _httpClient.PutAsJsonAsync($"api/appointments/{model.Id}", model);
                if (!response.IsSuccessStatusCode)
                {
                    var errorContent = await response.Content.ReadAsStringAsync();
                    Debug.WriteLine($"API PUT Error ({response.StatusCode}): {errorContent}");
                }
                return response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "AppointmentRepository call failed (API unreachable or returned an error).");
                return false;
            }
        }

        public async Task<List<string>> GetOccupiedSlotsAsync(int doctorId, DateTime date, int? ignoreAppointmentId = null)
        {
            try
            {
                var url = $"api/appointments/occupied-slots?doctorId={doctorId}&date={date:yyyy-MM-dd}";
                if (ignoreAppointmentId.HasValue)
                {
                    url += $"&ignoreAppointmentId={ignoreAppointmentId.Value}";
                }

                var response = await _httpClient.GetAsync(url);
                if (response.IsSuccessStatusCode)
                {
                    return await response.Content.ReadFromJsonAsync<List<string>>(_jsonOptions) ?? new List<string>();
                }
                return new List<string>();
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "AppointmentRepository call failed (API unreachable or returned an error).");
                return new List<string>();
            }
        }

        public async Task<List<AppointmentViewModel>> GetDailyScheduleAsync(int doctorId, DateTime date, CancellationToken ct = default)
        {
            try
            {
                var url = $"api/appointments/schedule?doctorId={doctorId}&date={date:yyyy-MM-dd}";
                var items = await _httpClient.GetFromJsonAsync<List<AppointmentViewModel>>(url, _jsonOptions, ct)
                            ?? new List<AppointmentViewModel>();
                var patients = (await GetPatientsAsync()).Where(p => p.Id.HasValue)
                    .GroupBy(p => p.Id!.Value).ToDictionary(g => g.Key, g => g.First());
                foreach (var item in items)
                {
                    if (patients.TryGetValue(item.PatientId, out var patient))
                    {
                        item.PatientName = !string.IsNullOrWhiteSpace(patient.FirstName)
                            ? $"{patient.FirstName} {patient.LastName}".Trim()
                            : $"Patient #{patient.Id}";
                        item.PatientPhone = patient.Phone;
                    }
                    else
                    {
                        item.PatientName = item.PatientId > 0 ? $"Patient #{item.PatientId}" : "N/A";
                    }
                }
                return items.OrderBy(i => i.AppointmentTime).ToList();
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "AppointmentRepository call failed (API unreachable or returned an error).");
                return new List<AppointmentViewModel>();
            }
        }

        public async Task<Doctor?> GetDoctorByIdAsync(int id, CancellationToken ct = default)
        {
            try
            {
                var response = await _httpClient.GetAsync($"api/doctors/{id}", ct);
                if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
                    return null;
                response.EnsureSuccessStatusCode();
                return await response.Content.ReadFromJsonAsync<Doctor>(_jsonOptions, ct);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "AppointmentRepository call failed (API unreachable or returned an error).");
                return null;
            }
        }

        public async Task<List<AppointmentViewModel>> GetDeletedAsync()
        {
            try
            {
                var appointments = await _httpClient.GetFromJsonAsync<List<AppointmentViewModel>>("api/appointments/deleted", _jsonOptions)
                                   ?? new List<AppointmentViewModel>();

                var doctors = (await GetDoctorsAsync())
                    .GroupBy(d => d.Id)
                    .ToDictionary(g => g.Key, g => g.First());

                var patients = (await GetPatientsAsync())
                    .Where(p => p.Id.HasValue)
                    .GroupBy(p => p.Id!.Value)
                    .ToDictionary(g => g.Key, g => g.First());

                foreach (var app in appointments)
                {
                    if (doctors.TryGetValue(app.DoctorId, out var doc))
                    {
                        app.DoctorName = $"{doc.FirstName} {doc.LastName}".Trim();
                        app.Specialty = doc.Specialty ?? string.Empty;
                    }
                    else
                    {
                        app.DoctorName = $"Doctor #{app.DoctorId}";
                    }

                    app.PatientName = patients.TryGetValue(app.PatientId, out var pat)
                        ? $"{pat.FirstName} {pat.LastName}".Trim()
                        : $"Patient #{app.PatientId}";
                }

                return appointments;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "AppointmentRepository call failed (API unreachable or returned an error).");
                return new List<AppointmentViewModel>();
            }
        }

        public async Task<bool> RestoreAsync(int id)
        {
            try
            {
                var response = await _httpClient.PostAsync($"api/appointments/{id}/restore", null);
                return response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "AppointmentRepository call failed (API unreachable or returned an error).");
                return false;
            }
        }

        public async Task<bool> PermanentDeleteAsync(int id)
        {
            try
            {
                var response = await _httpClient.DeleteAsync($"api/appointments/{id}/permanent");
                return response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "AppointmentRepository call failed (API unreachable or returned an error).");
                return false;
            }
        }
    }
}