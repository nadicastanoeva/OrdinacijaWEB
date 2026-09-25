using OrdinacijaWEB.Models;

namespace OrdinacijaWEB.Models
{
    public class HomeViewModel
    {
        public List<AppointmentViewModel> UpcomingAppointments { get; set; } = new();
        public List<AppointmentViewModel> TodaysSchedule { get; set; } = new();
        public string? DoctorName { get; set; }
    }
}