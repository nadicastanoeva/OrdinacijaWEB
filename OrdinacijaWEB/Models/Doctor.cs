namespace OrdinacijaWEB.Models
{
    public class Doctor
    {
        public int Id { get; set; }
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string Specialty { get; set; } = string.Empty;
        public string? Phone { get; set; }
        public bool IsActive { get; set; } = true;
        public TimeSpan WorkStartTime { get; set; } = new TimeSpan(8, 0, 0);
        public TimeSpan WorkEndTime { get; set; } = new TimeSpan(16, 0, 0);
        public string WorkDays { get; set; } = "1,2,3,4,5";


        public string FullName => $"{FirstName} {LastName}";
    }
}