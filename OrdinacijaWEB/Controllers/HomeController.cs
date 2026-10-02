using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using OrdinacijaWEB.Models;
using OrdinacijaWEB.Repositories;
using OrdinacijaWEB.Utils;
using System.Diagnostics;
using System.Globalization;
using System.Net.Http.Json;

namespace OrdinacijaWEB.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly IAppointmentRepository _repository;
        private readonly IWebHostEnvironment _environment;
        private readonly HttpClient _apiClient;

        public HomeController(ILogger<HomeController> logger, IAppointmentRepository repository, IWebHostEnvironment environment, IHttpClientFactory httpClientFactory)
        {
            _logger = logger;
            _repository = repository;
            _environment = environment;
            _apiClient = httpClientFactory.CreateClient("OrdinacijaAPI");
        }

        private async Task<T?> LoadAsync<T>(string url) where T : class
        {
            try
            {
                return await _apiClient.GetFromJsonAsync<T>(url);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Could not load {Url}", url);
                return null;
            }
        }

        private async Task<int> ResolveDoctorIdAsync()
        {
            if (int.TryParse(User.FindFirst("DoctorId")?.Value, out int claimId) && claimId > 0)
            {
                return claimId;
            }

            var doctors = await _repository.GetDoctorsAsync();
            return DoctorMatcher.FindByUsername(doctors, User.Identity?.Name)?.Id ?? 0;
        }

        public async Task<IActionResult> Index()
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                if (User.IsInRole("Administrator"))
                {
                    return RedirectToAction("AdminDashboard");
                }

                if (User.IsInRole("Doctor"))
                {
                    return RedirectToAction("DoctorDashboard");
                }
            }

            var model = new HomeViewModel();

            if (User.Identity?.IsAuthenticated != true)
            {
                model.PublicStats = await LoadAsync<PublicStatsViewModel>("api/publicstats");
                return View(model);
            }

            if (User.IsInRole("Patient"))
            {
                try
                {
                    if (int.TryParse(User.FindFirst("PatientId")?.Value, out int patientId))
                    {
                        var filter = new AppointmentFilterModel
                        {
                            PatientId = patientId,
                            FromDate = DateTime.Today,
                            PageNumber = 1,
                            PageSize = 5
                        };

                        var result = await _repository.GetFilteredAppointmentsAsync(filter);
                        model.UpcomingAppointments = (result?.Items ?? new List<AppointmentViewModel>())
                            .Where(a => a.Status == "Scheduled")
                            .OrderBy(a => a.AppointmentDate)
                            .ThenBy(a => a.AppointmentTime)
                            .Take(5)
                            .ToList();
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Could not load home data for user {User}", User.Identity?.Name);
                    model.LoadFailed = true;
                }
            }

            return View(model);
        }

        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> AdminDashboard()
        {
            return View(await LoadAsync<StatsViewModel>("api/stats/overview"));
        }

        [Authorize(Roles = "Doctor")]
        public async Task<IActionResult> DoctorDashboard(DateTime? date)
        {
            var model = new DoctorDashboardViewModel();
            var today = DateTime.Today;
            var selected = (date ?? today).Date;
            model.SelectedDate = selected;

            try
            {
                int doctorId = await ResolveDoctorIdAsync();
                if (doctorId <= 0)
                {
                    model.DoctorNotResolved = true;
                    return View(model);
                }

                model.DoctorId = doctorId;
                var doctor = await _repository.GetDoctorByIdAsync(doctorId);
                model.DoctorName = doctor?.FullName ?? string.Empty;

                var all = await _repository.GetAllFilteredAppointmentsAsync(new AppointmentFilterModel { DoctorId = doctorId });

                model.TotalAppointments = all.Count;
                model.PatientCount = all.Select(a => a.PatientId).Distinct().Count();
                model.ScheduledCount = all.Count(a => a.Status == "Scheduled");
                model.CompletedCount = all.Count(a => a.Status == "Completed");
                model.CanceledCount = all.Count(a => a.Status == "Canceled");

                model.UpcomingAppointments = all
                    .Where(a => a.Status == "Scheduled" && a.AppointmentDate.Date >= today)
                    .OrderBy(a => a.AppointmentDate)
                    .ThenBy(a => a.AppointmentTime)
                    .Take(6)
                    .ToList();

                var todays = await _repository.GetDailyScheduleAsync(doctorId, today);
                model.TodaysSchedule = todays.OrderBy(a => a.AppointmentTime).ToList();

                if (selected == today)
                {
                    model.DaySchedule = model.TodaysSchedule;
                }
                else
                {
                    var day = await _repository.GetDailyScheduleAsync(doctorId, selected);
                    model.DaySchedule = day.OrderBy(a => a.AppointmentTime).ToList();
                }

                var weekStart = selected.AddDays(-(((int)selected.DayOfWeek + 6) % 7));
                for (int i = 0; i < 7; i++)
                {
                    var d = weekStart.AddDays(i);
                    model.WeekCounts[d] = all.Count(a => a.Status != "Canceled" && a.AppointmentDate.Date == d);
                }

                var firstMonth = new DateTime(today.Year, today.Month, 1).AddMonths(-5);
                for (int i = 0; i < 6; i++)
                {
                    var start = firstMonth.AddMonths(i);
                    var end = start.AddMonths(1);
                    model.Monthly.Add(new LabelCount
                    {
                        Label = start.ToString("MMM yy", CultureInfo.InvariantCulture),
                        Count = all.Count(a => a.Status != "Canceled" && a.AppointmentDate >= start && a.AppointmentDate < end)
                    });
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Could not load doctor dashboard for user {User}", User.Identity?.Name);
                model.LoadFailed = true;
            }

            return View(model);
        }

        [AllowAnonymous]
        [Route("Account/AccessDenied")]
        public IActionResult AccessDenied()
        {
            return View();
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [AllowAnonymous]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error(int? statusCode = null)
        {
            var feature = HttpContext.Features.Get<IExceptionHandlerPathFeature>();
            var exception = feature?.Error;
            var traceId = Activity.Current?.Id ?? HttpContext.TraceIdentifier;

            var model = BuildErrorModel(exception, statusCode, traceId);

            if (exception != null)
                _logger.LogError(exception, "Unhandled exception. TraceId={TraceId} Path={Path}", traceId, feature?.Path);
            else
                _logger.LogWarning("Status code page {StatusCode}. TraceId={TraceId}", model.StatusCode, traceId);

            Response.StatusCode = model.StatusCode;

            if (IsAjaxRequest())
                return Json(new { success = false, message = model.Message, title = model.Title, traceId });

            return View(model);
        }

        private bool IsAjaxRequest()
        {
            var headers = Request.Headers;
            return string.Equals(headers["X-Requested-With"], "XMLHttpRequest", StringComparison.OrdinalIgnoreCase)
                   || headers["Accept"].ToString().Contains("application/json", StringComparison.OrdinalIgnoreCase);
        }

        private ErrorViewModel BuildErrorModel(Exception? exception, int? statusCode, string traceId)
        {
            var model = new ErrorViewModel { RequestId = traceId };

            if (exception != null)
            {
                switch (exception)
                {
                    case HttpRequestException:
                        model.StatusCode = 503;
                        model.Title = "Clinic server is unreachable";
                        model.Message = "We could not connect to the clinic service. Please check that it is running and try again in a moment.";
                        model.Icon = "bi-cloud-slash";
                        model.Tone = "warning";
                        model.CanRetry = true;
                        break;
                    case TaskCanceledException:
                    case TimeoutException:
                        model.StatusCode = 504;
                        model.Title = "The request timed out";
                        model.Message = "The server took too long to respond. Please try again.";
                        model.Icon = "bi-hourglass-split";
                        model.Tone = "warning";
                        model.CanRetry = true;
                        break;
                    case UnauthorizedAccessException:
                        model.StatusCode = 403;
                        model.Title = "Access denied";
                        model.Message = "You do not have permission to open this page.";
                        model.Icon = "bi-shield-lock";
                        break;
                    case KeyNotFoundException:
                        model.StatusCode = 404;
                        model.Title = "Not found";
                        model.Message = "The item you are looking for does not exist or was removed.";
                        model.Icon = "bi-search";
                        model.Tone = "info";
                        break;
                    default:
                        model.StatusCode = 500;
                        model.CanRetry = true;
                        break;
                }

                if (_environment.IsDevelopment())
                    model.TechnicalDetails = exception.ToString();

                return model;
            }

            model.StatusCode = statusCode is >= 400 and < 600 ? statusCode.Value : 500;
            switch (model.StatusCode)
            {
                case 400:
                    model.Title = "Bad request";
                    model.Message = "The request could not be understood. Please go back and try again.";
                    model.Icon = "bi-x-octagon";
                    model.Tone = "warning";
                    break;
                case 401:
                case 403:
                    model.Title = "Access denied";
                    model.Message = "You do not have permission to open this page.";
                    model.Icon = "bi-shield-lock";
                    break;
                case 404:
                    model.Title = "Page not found";
                    model.Message = "The page or record you are looking for does not exist or was moved.";
                    model.Icon = "bi-compass";
                    model.Tone = "info";
                    break;
                default:
                    model.CanRetry = model.StatusCode >= 500;
                    break;
            }

            return model;
        }
    }
}