using System.ComponentModel.DataAnnotations;

namespace OrdinacijaWEB.Models
{
    public class LoginViewModel
    {
        [Required(ErrorMessage = "Username is required.")]
        [StringLength(100, ErrorMessage = "Username is too long.")]
        public string Username { get; set; } = string.Empty;

        [Required(ErrorMessage = "Password is required.")]
        [StringLength(100, ErrorMessage = "Password is too long.")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;
    }
}