using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrdinacijaWEB.Models;
using OrdinacijaWEB.Repositories;
using OrdinacijaWEB.Utils;
using System.Diagnostics;
using Microsoft.AspNetCore.Diagnostics;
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

        private async Task<StatsViewModel?> LoadStatsAsync()
        {
            try
            {
                return await _apiClient.GetFromJsonAsync<StatsViewModel>("api/stats/overview");
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Could not load statistics");
                return null;
            }
        }

        public async Task<IActionResult> Index()
        {
            if (User.Identity != null && User.Identity.IsAuthenticated && User.IsInRole("Administrator"))
            {
                return RedirectToAction(nameof(AdminDashboard));
            }

            var model = new HomeViewModel();
            if (User.Identity == null || !User.Identity.IsAuthenticated)
            {
                model.Stats = await LoadStatsAsync();
            }

            if (User.Identity != null && User.Identity.IsAuthenticated)
            {
                try
                {
                    if (User.IsInRole("Patient"))
                    {
                        var patClaim = User.FindFirst("PatientId")?.Value;
                        if (int.TryParse(patClaim, out int patId))
                        {
                            var filter = new AppointmentFilterModel
                            {
                                PatientId = patId,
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
                    else if (User.IsInRole("Doctor"))
                    {
                        int docId = 0;
                        var docClaim = User.FindFirst("DoctorId")?.Value;
                        if (int.TryParse(docClaim, out int parsedId))
                        {
                            docId = parsedId;
                        }
                        else
                        {
                            var doctors = await _repository.GetDoctorsAsync();
                            var doctor = DoctorMatcher.FindByUsername(doctors, User.Identity.Name);
                            docId = doctor?.Id ?? 0;
                        }

                        if (docId > 0)
                        {
                            var today = await _repository.GetDailyScheduleAsync(docId, DateTime.Today);
                            model.TodaysSchedule = today.OrderBy(a => a.AppointmentTime).ToList();
                            model.DoctorId = docId;
                        }
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Could not load dashboard data for user {User}", User.Identity?.Name);
                    model.LoadFailed = true;
                }
            }

            return View(model);
        }

        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> AdminDashboard()
        {
            return View(await LoadStatsAsync());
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