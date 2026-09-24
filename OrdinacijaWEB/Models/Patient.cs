using System.ComponentModel.DataAnnotations;

namespace OrdinacijaWEB.Models
{
    public class Patient
    {
        public int? Id { get; set; }

        [Required(ErrorMessage = "First name is required.")]
        [RegularExpression(@"^[A-Za-zА-Яа-яЀ-ӿ\s'-]{2,50}$", ErrorMessage = "First name must contain only letters.")]
        [Display(Name = "First Name")]
        public string FirstName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Last name is required.")]
        [RegularExpression(@"^[A-Za-zА-Яа-яЀ-ӿ\s'-]{2,50}$", ErrorMessage = "Last name must contain only letters.")]
        [Display(Name = "Last Name")]
        public string LastName { get; set; } = string.Empty;

        [Required(ErrorMessage = "EMBG is required.")]
        [RegularExpression(@"^\d{13}$", ErrorMessage = "EMBG must be exactly 13 digits.")]
        [Display(Name = "EMBG")]
        public string EMBG { get; set; } = string.Empty;

        [RegularExpression(@"^0\d{7,8}$", ErrorMessage = "Phone number must start with 0 and contain 8-9 digits (e.g. 070123456).")]
        [Display(Name = "Phone Number")]
        public string? Phone { get; set; }

        [EmailAddress(ErrorMessage = "Invalid email address format.")]
        [StringLength(100, ErrorMessage = "Email cannot exceed 100 characters.")]
        [Display(Name = "Email Address")]
        public string? Email { get; set; }

        [Display(Name = "Full Name")]
        public string FullName => $"{FirstName} {LastName}";
    }
}