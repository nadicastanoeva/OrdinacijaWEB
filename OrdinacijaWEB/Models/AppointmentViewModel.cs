using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace OrdinacijaWEB.Models
{
    public class AppointmentViewModel
    {
        [JsonPropertyName("id")]
        public int Id { get; set; }

        [JsonPropertyName("doctorId")]
        [Range(1, int.MaxValue, ErrorMessage = "Please select a valid doctor.")]
        public int DoctorId { get; set; }

        [JsonPropertyName("patientId")]
        [Range(1, int.MaxValue, ErrorMessage = "Please select a valid patient.")]
        public int PatientId { get; set; }

        [JsonPropertyName("appointmentDate")]
        [Required(ErrorMessage = "Appointment date is required.")]
        public DateTime AppointmentDate { get; set; }

        [JsonPropertyName("appointmentTime")]
        [Required(ErrorMessage = "Appointment time is required.")]
        public TimeSpan AppointmentTime { get; set; }

        [JsonPropertyName("patientName")]
        public string PatientName { get; set; } = string.Empty;

        [JsonPropertyName("doctorName")]
        public string DoctorName { get; set; } = string.Empty;

        [JsonPropertyName("patientPhone")]
        public string? PatientPhone { get; set; }

        [JsonPropertyName("specialty")]
        public string Specialty { get; set; } = string.Empty;

        [JsonPropertyName("status")]
        [Required(ErrorMessage = "Status is required.")]
        public string Status { get; set; } = string.Empty;

        [JsonPropertyName("notes")]
        [StringLength(1000, ErrorMessage = "Notes cannot exceed 1000 characters.")]
        public string? Notes { get; set; }
    }
}