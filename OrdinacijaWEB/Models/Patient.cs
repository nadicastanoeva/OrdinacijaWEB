namespace OrdinacijaWEB.Models
{
    public class Patient
    {
        public int Id { get; set; }
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string EMBG { get; set; } = string.Empty;
        public string? Phone { get; set; }
        public string? Email { get; set; }

        public string FullName => $"{FirstName} {LastName}";
    }
}
