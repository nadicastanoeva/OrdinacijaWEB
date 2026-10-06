using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrdinacijaWEB.Models;
using OrdinacijaWEB.Repositories;
using OrdinacijaWEB.Utils;
using System.Net.Http.Json;

namespace OrdinacijaWEB.Controllers
{
    [Authorize]
    public class ReviewsController : Controller
    {
        private readonly IReviewRepository _reviewRepository;
        private readonly IAppointmentRepository _appointmentRepository;
        private readonly HttpClient _httpClient;

        public ReviewsController(
            IReviewRepository reviewRepository,
            IAppointmentRepository appointmentRepository,
            IHttpClientFactory httpClientFactory)
        {
            _reviewRepository = reviewRepository;
            _appointmentRepository = appointmentRepository;
            _httpClient = httpClientFactory.CreateClient("OrdinacijaAPI");
        }

        private int? CurrentPatientId =>
            int.TryParse(User.FindFirst("PatientId")?.Value, out var id) ? id : null;

        private async Task<int?> GetCurrentDoctorIdAsync()
        {
            if (int.TryParse(User.FindFirst("DoctorId")?.Value, out var claimId)) return claimId;

            var all = await _httpClient.GetFromJsonAsync<List<Doctor>>("api/doctors") ?? new List<Doctor>();
            return DoctorMatcher.FindByUsername(all, User.Identity?.Name)?.Id;
        }

        public async Task<IActionResult> Index()
        {
            if (User.IsInRole("Doctor"))
            {
                var ownId = await GetCurrentDoctorIdAsync();
                if (ownId == null) return RedirectToAction("Index", "Home");
                return RedirectToAction(nameof(Doctor), new { id = ownId.Value });
            }

            var doctors = await _httpClient.GetFromJsonAsync<List<Doctor>>("api/doctors") ?? new List<Doctor>();
            var summaries = await _reviewRepository.GetAllSummariesAsync();

            var items = doctors
                .Select(d => new DoctorRatingListItem
                {
                    Doctor = d,
                    Summary = summaries.TryGetValue(d.Id, out var s) ? s : new DoctorRatingSummaryViewModel { DoctorId = d.Id }
                })
                .OrderByDescending(i => i.Summary.AverageRating)
                .ThenByDescending(i => i.Summary.ReviewCount)
                .ToList();

            return View(items);
        }

        public async Task<IActionResult> Doctor(int id)
        {
            if (User.IsInRole("Doctor"))
            {
                var ownId = await GetCurrentDoctorIdAsync();
                if (ownId == null || ownId.Value != id) return Forbid();
            }

            var doctor = await _httpClient.GetFromJsonAsync<Doctor>($"api/doctors/{id}");
            if (doctor == null) return NotFound();

            return View(new DoctorReviewsPageViewModel
            {
                Doctor = doctor,
                Summary = await _reviewRepository.GetSummaryAsync(id),
                Reviews = await _reviewRepository.GetByDoctorAsync(id)
            });
        }

        [HttpGet]
        [Authorize(Roles = "Patient")]
        public async Task<IActionResult> Create(int appointmentId)
        {
            var (model, error) = await BuildCreateModelAsync(appointmentId);
            if (model == null)
            {
                TempData["Error"] = error;
                return RedirectToAction("Index", "Appointments");
            }
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Patient")]
        public async Task<IActionResult> Create(ReviewCreateViewModel input)
        {
            var (model, error) = await BuildCreateModelAsync(input.AppointmentId);
            if (model == null)
            {
                TempData["Error"] = error;
                return RedirectToAction("Index", "Appointments");
            }

            input.DoctorName = model.DoctorName;
            input.Specialty = model.Specialty;
            input.AppointmentDate = model.AppointmentDate;

            if (!ModelState.IsValid) return View(input);

            var (success, message) = await _reviewRepository.CreateAsync(input);
            if (!success)
            {
                ModelState.AddModelError(string.Empty, message);
                return View(input);
            }

            TempData["Success"] = message;
            return RedirectToAction("Index", "Appointments");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> Delete(int id, int doctorId)
        {
            if (await _reviewRepository.SoftDeleteAsync(id))
                TempData["Success"] = "Review removed.";
            else
                TempData["Error"] = "Could not remove the review.";

            return RedirectToAction(nameof(Doctor), new { id = doctorId });
        }

        private async Task<(ReviewCreateViewModel? Model, string? Error)> BuildCreateModelAsync(int appointmentId)
        {
            var appointment = await _appointmentRepository.GetByIdAsync(appointmentId);
            if (appointment == null)
                return (null, "Appointment not found.");

            if (CurrentPatientId == null || appointment.PatientId != CurrentPatientId.Value)
                return (null, "You can only review your own appointments.");

            if (!string.Equals(appointment.Status, "Completed", StringComparison.OrdinalIgnoreCase))
                return (null, "You can review a doctor only after the appointment is completed.");

            var reviewed = await _reviewRepository.GetReviewedAppointmentIdsAsync(CurrentPatientId.Value);
            if (reviewed.Contains(appointmentId))
                return (null, "You have already reviewed this appointment.");

            return (new ReviewCreateViewModel
            {
                AppointmentId = appointment.Id,
                DoctorName = appointment.DoctorName,
                Specialty = appointment.Specialty,
                AppointmentDate = appointment.AppointmentDate
            }, null);
        }
    }
}