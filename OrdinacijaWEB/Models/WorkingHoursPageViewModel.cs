namespace OrdinacijaWEB.Models
{
    public class WorkingHoursPageViewModel
    {
        public int DoctorId { get; set; }
        public TimeSpan DefaultStartTime { get; set; } = new TimeSpan(8, 0, 0);
        public TimeSpan DefaultEndTime { get; set; } = new TimeSpan(16, 0, 0);
        public string DefaultWorkDays { get; set; } = "1,2,3,4,5";
        public List<DoctorWorkingHours> Exceptions { get; set; } = new();

    }
}