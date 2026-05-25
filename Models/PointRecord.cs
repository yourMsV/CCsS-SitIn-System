using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SitIn.Models
{
    public class PointRecord
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string IdNumber { get; set; } = "";

        /// <summary>The sit-in session this point was awarded for.</summary>
        public int SitInRecordId { get; set; }

        public DateTime AwardedAt { get; set; } = DateTime.Now;

        [ForeignKey("IdNumber")]
        public Student? Student { get; set; }

        [ForeignKey("SitInRecordId")]
        public SitInRecord? SitInRecord { get; set; }
    }
}
