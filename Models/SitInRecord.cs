using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SitIn.Models
{
    public class SitInRecord
    {
        [Key]
        public int Id { get; set; }
        [Required]
        public string IdNumber { get; set; } = "";
        [Required]
        public string FullName { get; set; } = "";
        [Required]
        public string Course { get; set; } = "";
        [Required]
        public string YearLevel { get; set; } = "";
        [Required]
        public string Reason { get; set; } = "";
        public string? Room { get; set; }
        public string? PcNumber { get; set; }
        public DateTime TimeIn { get; set; } = DateTime.Now;
        public DateTime? TimeOut { get; set; }
        public bool IsActive { get; set; } = true;
        public bool HasFeedback { get; set; } = false;

        [ForeignKey("IdNumber")]
        public Student? Student { get; set; }
    }
}
