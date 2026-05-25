using System.ComponentModel.DataAnnotations;

namespace SitIn.Models
{
    public class Announcement
    {
        [Key]
        public int Id { get; set; }
        [Required]
        public string Content { get; set; } = "";
        public string PostedBy { get; set; } = "CCS Admin";
        public DateTime PostedDate { get; set; } = DateTime.Now;
    }
}
