using System.ComponentModel.DataAnnotations;

namespace OrdinacijaWEB.Models
{
    public class Patient
    {
        public int? Id { get; set; }

        [Required(ErrorMessage = "First name is required.")]
        [Display(Name = "First Name")]
        public string FirstName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Last name is required.")]
        [Display(Name = "Last Name")]
        public string LastName { get; set; } = string.Empty;

        [Required(ErrorMessage = "EMBG is required.")]
        [StringLength(13, MinimumLength = 13, ErrorMessage = "EMBG must be exactly 13 digits.")]
        [Display(Name = "EMBG")]
        public string EMBG { get; set; } = string.Empty;

        [Display(Name = "Phone Number")]
        public string? Phone { get; set; }

        [EmailAddress(ErrorMessage = "Invalid email address format.")]
        [Display(Name = "Email Address")]
        public string? Email { get; set; }

        [Display(Name = "Full Name")]
        public string FullName => $"{FirstName} {LastName}";
    }
}