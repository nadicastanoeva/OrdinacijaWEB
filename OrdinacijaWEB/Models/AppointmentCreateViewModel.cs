using System.ComponentModel.DataAnnotations;

namespace OrdinacijaWEB.Models
{
    public class AppointmentCreateViewModel
    {
        [Required(ErrorMessage = "Patient name is required.")]
        public string PatientName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Doctor selection is required.")]
        public int DoctorId { get; set; }

        [Required(ErrorMessage = "Appointment date and time are required.")]
        public DateTime AppointmentDate { get; set; } = DateTime.Now;

        public string Status { get; set; } = "Scheduled";
    }
}