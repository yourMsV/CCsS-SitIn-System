using System.ComponentModel.DataAnnotations;

namespace SitIn.Models
{
    public class LabRule
    {
        [Key]
        public int Id { get; set; }
        [Required]
        public string RuleText { get; set; } = "";
        public int Order { get; set; } = 0;
        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}
