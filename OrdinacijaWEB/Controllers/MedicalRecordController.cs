using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Net.Http.Json;
using OrdinacijaWEB.Models;
using OrdinacijaWEB.Repositories;

namespace OrdinacijaWEB.Controllers
{
    
    [Authorize]
    public class MedicalRecordController : Controller
    {
        private readonly IMedicalRecordRepository _medicalRecordRepository;
        private readonly IAppointmentRepository _appointmentRepository;
        private readonly HttpClient _httpClient;

        public MedicalRecordController(
            IMedicalRecordRepository medicalRecordRepository,
            IAppointmentRepository appointmentRepository,
            IHttpClientFactory httpClientFactory)
        {
            _medicalRecordRepository = medicalRecordRepository;
            _appointmentRepository = appointmentRepository;
            _httpClient = httpClientFactory.CreateClient("OrdinacijaAPI");
        }

        [Authorize(Roles = "Doctor,Administrator")]
        [HttpGet]
        public async Task<IActionResult> Create(int appointmentId)
        {
            var appointment = await _appointmentRepository.GetByIdAsync(appointmentId);
            if (appointment == null)
            {
                return NotFound();
            }

            ViewBag.PatientName = appointment.PatientName;
            ViewBag.DoctorName = appointment.DoctorName;

            var model = new MedicalRecordViewModel
            {
                AppointmentId = appointment.Id,
                PatientId = appointment.PatientId,
                DoctorId = appointment.DoctorId
            };

            return View(model);
        }

        [Authorize(Roles = "Doctor,Administrator")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(MedicalRecordViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            await _medicalRecordRepository.AddAsync(model);

            var appointment = await _appointmentRepository.GetByIdAsync(model.AppointmentId);
            if (appointment != null)
            {
                appointment.Status = "Completed";
                await _appointmentRepository.UpdateAsync(appointment);
            }

            TempData["Success"] = "Medical record saved and appointment completed successfully!";
            return RedirectToAction("Index", "Appointments");
        }

        public async Task<IActionResult> Details(int id)
        {
            var record = await _httpClient.GetFromJsonAsync<MedicalRecordViewModel>($"api/MedicalRecord/{id}");
            if (record == null)
                return NotFound();

            var patient = await _httpClient.GetFromJsonAsync<Patient>($"api/patients/{record.PatientId}");
            var doctor = await _httpClient.GetFromJsonAsync<Doctor>($"api/doctors/{record.DoctorId}");

            if (patient != null)
                record.PatientName = $"{patient.FirstName} {patient.LastName}";
            if (doctor != null)
                record.DoctorName = $"{doctor.FirstName} {doctor.LastName}";

            return View(record);
        }
    }
}