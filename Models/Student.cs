using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SitIn.Models
{
    public class Student
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.None)]
        [Required]
        [Display(Name = "ID Number")]
        public string IdNumber { get; set; } = "";

        [Required]
        [Display(Name = "Last Name")]
        public string LastName { get; set; } = "";

        [Required]
        [Display(Name = "First Name")]
        public string FirstName { get; set; } = "";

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

        [Required]
        [DataType(DataType.Password)]
        public string Password { get; set; } = "";

        [NotMapped]
        [Required]
        [DataType(DataType.Password)]
        [Compare("Password", ErrorMessage = "Passwords do not match")]
        [Display(Name = "Confirm Password")]
        public string ConfirmPassword { get; set; } = "";


        public int SitInCredits { get; set; } = 30;


        public string? ProfilePicture { get; set; }


        public bool IsCurrentlySittingIn { get; set; } = false;

        /// <summary>Accumulated points awarded by admin. Every 3 points adds +1 to SitInCredits.</summary>
        public int AccumulatedPoints { get; set; } = 0;

        public string FullName => $"{FirstName} {(MiddleName != null ? MiddleName + " " : "")}{LastName}";
    }
}
