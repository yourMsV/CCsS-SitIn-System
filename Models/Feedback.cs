using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SitIn.Models
{
    public class Feedback
    {
        [Key]
        public int Id { get; set; }
        [Required]
        public int SitInRecordId { get; set; }
        [Required]
        public string IdNumber { get; set; } = "";
        public string FullName { get; set; } = "";
        [Required]
        public string Message { get; set; } = "";
        public int Rating { get; set; } = 5;
        public DateTime SubmittedAt { get; set; } = DateTime.Now;

        [ForeignKey("SitInRecordId")]
        public SitInRecord? SitInRecord { get; set; }
    }
}
