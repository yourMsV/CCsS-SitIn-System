using System.ComponentModel.DataAnnotations;

namespace SitIn.Models
{
    public class EditProfileModel
    {
        public string IdNumber { get; set; } = "";

        [Required]
        [Display(Name = "First Name")]
        public string FirstName { get; set; } = "";

        [Required]
        [Display(Name = "Last Name")]
        public string LastName { get; set; } = "";

        [Display(Name = "Middle Name")]
        public string? MiddleName { get; set; }

        [Required]
        public string Course { get; set; } = "";

        [Required]
        [Display(Name = "Year Level")]
        public string YearLevel { get; set; } = "";

        [Required]
        [EmailAddress]
        public string Email { get; set; } = "";

        public string? Address { get; set; }

        [DataType(DataType.Password)]
        [Display(Name = "New Password (leave blank to keep current)")]
        public string? NewPassword { get; set; }

        [DataType(DataType.Password)]
        [Compare("NewPassword", ErrorMessage = "Passwords do not match")]
        [Display(Name = "Confirm New Password")]
        public string? ConfirmNewPassword { get; set; }

        public IFormFile? ProfilePicture { get; set; }
        public string? ExistingProfilePicture { get; set; }
    }
}
