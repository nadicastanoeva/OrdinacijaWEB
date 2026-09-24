using System.ComponentModel.DataAnnotations;

namespace OrdinacijaWEB.Models
{
    public class Doctor
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "First name is required.")]
        [RegularExpression(@"^[A-Za-zА-Яа-яЀ-ӿ\s'-]{2,50}$", ErrorMessage = "First name must contain only letters.")]
        [Display(Name = "First Name")]
        public string FirstName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Last name is required.")]
        [RegularExpression(@"^[A-Za-zА-Яа-яЀ-ӿ\s'-]{2,50}$", ErrorMessage = "Last name must contain only letters.")]
        [Display(Name = "Last Name")]
        public string LastName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Specialty is required.")]
        [RegularExpression(@"^[A-Za-zА-Яа-яЀ-ӿ\s'-]{2,50}$", ErrorMessage = "Specialty must contain only letters.")]
        [Display(Name = "Specialty")]
        public string Specialty { get; set; } = string.Empty;

        [RegularExpression(@"^0\d{7,8}$", ErrorMessage = "Phone number must start with 0 and contain 8-9 digits (e.g. 070123456).")]
        [Display(Name = "Phone Number")]
        public string? Phone { get; set; }

        [Display(Name = "Active")]
        public bool IsActive { get; set; } = true;

        [Required(ErrorMessage = "Work start time is required.")]
        [Display(Name = "Work Start Time")]
        public TimeSpan WorkStartTime { get; set; } = new TimeSpan(8, 0, 0);

        [Required(ErrorMessage = "Work end time is required.")]
        [Display(Name = "Work End Time")]
        public TimeSpan WorkEndTime { get; set; } = new TimeSpan(16, 0, 0);

        [Required(ErrorMessage = "Working days are required.")]
        [RegularExpression(@"^[1-7](,[1-7])*$", ErrorMessage = "Working days must be numbers 1-7 separated by commas (e.g. 1,2,3,4,5).")]
        [Display(Name = "Working Days")]
        public string WorkDays { get; set; } = "1,2,3,4,5";

        public string FullName => $"{FirstName} {LastName}";
    }
}