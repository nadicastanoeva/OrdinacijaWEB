using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrdinacijaWEB.Models;
using OrdinacijaWEB.Repositories;
using OrdinacijaWEB.Utils;
using System.Diagnostics;

namespace OrdinacijaWEB.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly IAppointmentRepository _repository;

        public HomeController(ILogger<HomeController> logger, IAppointmentRepository repository)
        {
            _logger = logger;
            _repository = repository;
        }

        public async Task<IActionResult> Index()
        {
            if (User.Identity != null && User.Identity.IsAuthenticated && User.IsInRole("Administrator"))
            {
                return RedirectToAction(nameof(AdminDashboard));
            }

            var model = new HomeViewModel();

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
                            var filter = new AppointmentFilterModel
                            {
                                DoctorId = docId,
                                FromDate = DateTime.Today,
                                ToDate = DateTime.Today,
                                PageNumber = 1,
                                PageSize = 100
                            };

                            var result = await _repository.GetFilteredAppointmentsAsync(filter);
                            model.TodaysSchedule = (result?.Items ?? new List<AppointmentViewModel>())
                                .OrderBy(a => a.AppointmentTime)
                                .ToList();

                            model.DoctorName = model.TodaysSchedule.FirstOrDefault()?.DoctorName;
                        }
                    }
                }
                catch
                {
                }
            }

            return View(model);
        }

        [Authorize(Roles = "Administrator")]
        public IActionResult AdminDashboard()
        {
            return View();
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}