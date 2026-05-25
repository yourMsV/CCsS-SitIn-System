using System.ComponentModel.DataAnnotations;

namespace SitIn.Models
{
    public class LoginModel
    {
        [Required]
        [Display(Name = "ID Number")]
        public string IdNumber { get; set; } = "";

        [Required]
        [DataType(DataType.Password)]
        public string Password { get; set; } = "";

        public bool RememberMe { get; set; }
    }
}
