namespace OrdinacijaWEB.Models
{
    public class AppointmentEditViewModel : AppointmentViewModel
    {
        public string? Anamnesis { get; set; }
        public string? Diagnosis { get; set; }
        public string? Therapy { get; set; }

        public bool ScheduleFollowUp { get; set; }
        public DateTime? FollowUpDate { get; set; }
        public TimeSpan? FollowUpTime { get; set; }

        public static AppointmentEditViewModel From(AppointmentViewModel a) => new()
        {
            Id = a.Id,
            DoctorId = a.DoctorId,
            PatientId = a.PatientId,
            AppointmentDate = a.AppointmentDate,
            AppointmentTime = a.AppointmentTime,
            PatientName = a.PatientName,
            DoctorName = a.DoctorName,
            PatientPhone = a.PatientPhone,
            Specialty = a.Specialty,
            Status = a.Status,
            Notes = a.Notes
        };
    }
}