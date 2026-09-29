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

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> Delete(int id, int patientId)
        {
            bool success = await _medicalRecordRepository.SoftDeleteAsync(id);

            if (success)
                TempData["Success"] = "Medical record deleted.";
            else
                TempData["Error"] = "Error deleting medical record.";

            return RedirectToAction("Details", "Patients", new { id = patientId });
        }

        [HttpGet]
        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> Deleted()
        {
            var records = await _medicalRecordRepository.GetDeletedAsync();

            var patients = (await _appointmentRepository.GetPatientsAsync())
                .Where(p => p.Id.HasValue)
                .GroupBy(p => p.Id!.Value)
                .ToDictionary(g => g.Key, g => g.First());

            var doctors = (await _appointmentRepository.GetDoctorsAsync())
                .GroupBy(d => d.Id)
                .ToDictionary(g => g.Key, g => g.First());

            foreach (var record in records)
            {
                record.PatientName = patients.TryGetValue(record.PatientId, out var patient)
                    ? $"{patient.FirstName} {patient.LastName}".Trim()
                    : $"Patient #{record.PatientId}";

                record.DoctorName = doctors.TryGetValue(record.DoctorId, out var doctor)
                    ? $"{doctor.FirstName} {doctor.LastName}".Trim()
                    : $"Doctor #{record.DoctorId}";
            }

            return View(records);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> Restore(int id)
        {
            bool success = await _medicalRecordRepository.RestoreAsync(id);

            if (success)
                TempData["Success"] = "Medical record restored successfully.";
            else
                TempData["Error"] = "Error restoring medical record. Its appointment may still be deleted.";

            return RedirectToAction(nameof(Deleted));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> PermanentDelete(int id)
        {
            bool success = await _medicalRecordRepository.PermanentDeleteAsync(id);

            if (success)
                TempData["Success"] = "Medical record permanently deleted.";
            else
                TempData["Error"] = "Error permanently deleting medical record.";

            return RedirectToAction(nameof(Deleted));
        }
    }
}