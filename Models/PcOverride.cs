using System;
using System.ComponentModel.DataAnnotations;

namespace SitIn.Models
{
    public class PcOverride
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string Room { get; set; } = "";

        [Required]
        public string PcNumber { get; set; } = "";

        /// <summary>Free | Reserved | Walk-in | Maintenance</summary>
        [Required]
        public string Status { get; set; } = "Free";

        public DateTime UpdatedAt { get; set; } = DateTime.Now;
    }
}
