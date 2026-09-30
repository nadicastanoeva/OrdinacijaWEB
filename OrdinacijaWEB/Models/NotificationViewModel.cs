namespace OrdinacijaWEB.Models
{
    public class NotificationViewModel
    {
        public int Id { get; set; }
        public int? UserId { get; set; }
        public int? PatientId { get; set; }
        public int? DoctorId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public string Type { get; set; } = "Info";
        public bool IsRead { get; set; }
        public DateTime CreatedAt { get; set; }
        public int? RelatedAppointmentId { get; set; }
        public DateTime? DeletedAt { get; set; }

        public string IconClass => Type switch
        {
            "Success" => "bi-check-circle-fill",
            "Warning" => "bi-exclamation-triangle-fill",
            "Error" => "bi-x-octagon-fill",
            _ => "bi-info-circle-fill"
        };

        public string ColorClass => Type switch
        {
            "Success" => "text-success",
            "Warning" => "text-warning",
            "Error" => "text-danger",
            _ => "text-primary"
        };

        public string BorderClass => Type switch
        {
            "Success" => "border-success",
            "Warning" => "border-warning",
            "Error" => "border-danger",
            _ => "border-primary"
        };
    }
}