using System.ComponentModel.DataAnnotations;

namespace OrdinacijaWEB.Models
{
    public class AppointmentCreateViewModel
    {
        [Required(ErrorMessage = "Patient selection is required.")]
        public int PatientId { get; set; }

        [Required(ErrorMessage = "Doctor selection is required.")]
        public int DoctorId { get; set; }

        [Required(ErrorMessage = "Appointment date is required.")]
        [DataType(DataType.Date)]
        public DateTime AppointmentDate { get; set; } = DateTime.Now;

        [Required(ErrorMessage = "Appointment time selection is required.")]
        public TimeSpan AppointmentTime { get; set; }

        public string Status { get; set; } = "Scheduled";
    }
}