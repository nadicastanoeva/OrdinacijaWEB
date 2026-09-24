using System.ComponentModel.DataAnnotations;

namespace OrdinacijaWEB.Models
{
    public class AppointmentCreateViewModel
    {
        [Required(ErrorMessage = "Patient selection is required.")]
        [Range(1, int.MaxValue, ErrorMessage = "Please select a valid patient.")]
        public int PatientId { get; set; }

        [Required(ErrorMessage = "Doctor selection is required.")]
        [Range(1, int.MaxValue, ErrorMessage = "Please select a valid doctor.")]
        public int DoctorId { get; set; }

        [Required(ErrorMessage = "Appointment date is required.")]
        [DataType(DataType.Date)]
        public DateTime AppointmentDate { get; set; } = DateTime.Now;

        [Required(ErrorMessage = "Appointment time selection is required.")]
        public TimeSpan AppointmentTime { get; set; }

        public string Status { get; set; } = "Scheduled";
    }
}