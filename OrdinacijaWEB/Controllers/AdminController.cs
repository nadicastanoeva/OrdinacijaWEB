using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrdinacijaWEB.Repositories;
using OrdinacijaWEB.Models;

namespace OrdinacijaWEB.Controllers
{
    [Authorize(Roles = "Administrator")]
    public class AdminController : Controller
    {
        private readonly IAppointmentRepository _appointmentRepository;

        public AdminController(IAppointmentRepository appointmentRepository)
        {
            _appointmentRepository = appointmentRepository;
        }

        // GET: Admin/CreatePatient
        [HttpGet]
        public IActionResult CreatePatient()
        {
            return View();
        }

        // POST: Admin/CreatePatient
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreatePatient(Patient patient)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    await _appointmentRepository.CreatePatientAsync(patient);

                    TempData["SuccessMessage"] = "Patient successfully created and saved to the database!";
                    return RedirectToAction("AdminDashboard", "Home");
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError(string.Empty, "Error saving to database: " + ex.Message);
                }
            }

            return View(patient);
        }
    }
}