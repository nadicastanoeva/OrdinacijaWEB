namespace OrdinacijaWEB.Models
{
    public class AuditLogEntryDto
    {
        public int Id { get; set; }
        public DateTime LogTime { get; set; }
        public int? UserId { get; set; }
        public string? Username { get; set; }
        public string? UserRole { get; set; }
        public string Action { get; set; } = string.Empty;
        public string Entity { get; set; } = string.Empty;
        public string? EntityId { get; set; }
        public string? HttpMethod { get; set; }
        public string? Endpoint { get; set; }
        public int? StatusCode { get; set; }
        public string? IpAddress { get; set; }
        public string? Details { get; set; }
        public bool CanRestore { get; set; }
    }

    public class AuditLogPageDto
    {
        public List<AuditLogEntryDto> Items { get; set; } = new();
        public int TotalCount { get; set; }
        public int Page { get; set; }
        public int PageSize { get; set; }
    }

    public class AuditLogViewModel
    {
        public string? Entity { get; set; }
        public string? ActionType { get; set; }
        public string? Username { get; set; }
        public DateTime? From { get; set; }
        public DateTime? To { get; set; }
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 25;

        public AuditLogPageDto Result { get; set; } = new();
        public string? Error { get; set; }

        public int TotalPages => PageSize <= 0 ? 0 : (int)Math.Ceiling(Result.TotalCount / (double)PageSize);

        public static readonly string[] Entities =
            { "Appointments", "Patients", "Doctors", "DoctorWorkingHours", "MedicalRecord", "Notifications", "Auth" };
    }
}