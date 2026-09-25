namespace OrdinacijaWEB.Models
{
    public class AppointmentFilterModel
    {
        public int? DoctorId { get; set; }
        public int? PatientId { get; set; }
        public string? Specialty { get; set; }
        public string? Status { get; set; }
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        public string? SearchTerm { get; set; }

        public int PageNumber { get; set; } = 1;
        public int PageSize { get; set; } = 10;
    }
}