using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SitIn.Models
{
    public class Reservation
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
        public string Room { get; set; } = "";

        // Either a PC number or "Any"
        public string? PcNumber { get; set; }

        [Required]
        public string Reason { get; set; } = "";

        [Required]
        public DateTime ReservationDate { get; set; }

        [Required]
        public string TimeSlot { get; set; } = ""; // e.g. "08:00 AM - 10:00 AM"

        public string Status { get; set; } = "Pending"; // Pending, Approved, Rejected

        public string? AdminRemarks { get; set; }

        public DateTime RequestedAt { get; set; } = DateTime.Now;

        public DateTime? DecidedAt { get; set; }

        [ForeignKey("IdNumber")]
        public Student? Student { get; set; }
    }
}
