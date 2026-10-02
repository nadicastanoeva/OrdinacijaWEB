namespace OrdinacijaWEB.Models
{
    public class DoctorDashboardViewModel
    {
        public int DoctorId { get; set; }
        public string DoctorName { get; set; } = string.Empty;
        public int PatientCount { get; set; }
        public int TotalAppointments { get; set; }
        public int ScheduledCount { get; set; }
        public int CompletedCount { get; set; }
        public int CanceledCount { get; set; }
        public DateTime SelectedDate { get; set; } = DateTime.Today;
        public List<AppointmentViewModel> TodaysSchedule { get; set; } = new();
        public List<AppointmentViewModel> DaySchedule { get; set; } = new();
        public Dictionary<DateTime, int> WeekCounts { get; set; } = new();
        public List<AppointmentViewModel> UpcomingAppointments { get; set; } = new();
        public List<LabelCount> Monthly { get; set; } = new();
        public bool LoadFailed { get; set; }
        public bool DoctorNotResolved { get; set; }
    }
}