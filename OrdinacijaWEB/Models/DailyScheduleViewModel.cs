namespace OrdinacijaWEB.Models
{
    public class DailyScheduleViewModel
    {
        public DateTime Date { get; set; } = DateTime.Today;
        public int DoctorId { get; set; }
        public string DoctorName { get; set; } = string.Empty;
        public string Specialty { get; set; } = string.Empty;

        public TimeSpan? WorkStart { get; set; }
        public TimeSpan? WorkEnd { get; set; }
        public bool IsDayOff { get; set; }
        public string? DayOffReason { get; set; }
        public bool HasCustomHours { get; set; }
        public HashSet<int> WorkDays { get; set; } = new() { 1, 2, 3, 4, 5 };

        public List<ScheduleSlot> Slots { get; set; } = new();
        public List<AppointmentViewModel> Canceled { get; set; } = new();

        public int Total { get; set; }
        public int Completed { get; set; }
        public int InProgress { get; set; }
        public int Upcoming { get; set; }
        public int FreeSlots { get; set; }
        public int ProgressPercent => Total == 0 ? 0 : (int)Math.Round(Completed * 100.0 / Total);

        public AppointmentViewModel? Current { get; set; }
        public AppointmentViewModel? Next { get; set; }

        public bool CanPickDoctor { get; set; }
        public List<DoctorOption> Doctors { get; set; } = new();
        public bool NoDoctorSelected { get; set; }

        public bool IsToday => Date.Date == DateTime.Today;
        public bool IsPast => Date.Date < DateTime.Today;
        public DateTime PrevDate => Date.AddDays(-1);
        public DateTime NextDate => Date.AddDays(1);

        public IEnumerable<DateTime> WeekStrip
        {
            get
            {
                int offset = ((int)Date.DayOfWeek + 6) % 7; // ponedelnik = 0
                var monday = Date.Date.AddDays(-offset);
                return Enumerable.Range(0, 7).Select(i => monday.AddDays(i));
            }
        }

        public bool IsWorkDay(DateTime d)
        {
            int iso = d.DayOfWeek == DayOfWeek.Sunday ? 7 : (int)d.DayOfWeek;
            return WorkDays.Contains(iso);
        }
    }

    public class ScheduleSlot
    {
        public TimeSpan Start { get; set; }
        public TimeSpan End { get; set; }
        public AppointmentViewModel? Appointment { get; set; }
        public bool IsFree => Appointment == null;
        public bool IsPast { get; set; }
        public bool IsNow { get; set; }
        public bool IsOutsideHours { get; set; }

        public string StatusKey => Appointment == null ? "free" : StatusKeyOf(Appointment.Status);

        public static string StatusKeyOf(string? status) => (status ?? string.Empty).Replace(" ", "").ToLowerInvariant() switch
        {
            "inprogress" => "progress",
            "completed" => "completed",
            "canceled" or "cancelled" => "canceled",
            _ => "scheduled"
        };
    }

    public class DoctorOption
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Specialty { get; set; } = string.Empty;
    }
}