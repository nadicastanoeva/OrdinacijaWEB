namespace OrdinacijaWEB.Models
{
    public class HomeViewModel
    {
        public List<AppointmentViewModel> UpcomingAppointments { get; set; } = new();
        public bool LoadFailed { get; set; }
        public PublicStatsViewModel? PublicStats { get; set; }
    }
}