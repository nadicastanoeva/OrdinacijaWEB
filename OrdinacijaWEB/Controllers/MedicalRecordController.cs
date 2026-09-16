using Microsoft.AspNetCore.Mvc;
using OrdinacijaWEB.Models;
using OrdinacijaWEB.Repositories;

namespace OrdinacijaWEB.Controllers
{
    public class MedicalRecordController : Controller
    {
        private readonly IMedicalRecordRepository _medicalRecordRepository;
        private readonly IAppointmentRepository _appointmentRepository;

        public MedicalRecordController(
            IMedicalRecordRepository medicalRecordRepository,
            IAppointmentRepository appointmentRepository)
        {
            _medicalRecordRepository = medicalRecordRepository;
            _appointmentRepository = appointmentRepository;
        }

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
    }
}