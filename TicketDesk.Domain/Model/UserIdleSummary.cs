using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TicketDesk.Domain.Model
{
    [Table("UserIdleSummaries")]
    public class UserIdleSummary
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [StringLength(128)]
        public string UserId { get; set; }

        [Required]
        [Column(TypeName = "date")]
        public DateTime SummaryDate { get; set; }

        [Required]
        public int TotalWorkingMinutes { get; set; }

        [Required]
        public int TotalTaskMinutes { get; set; }

        [Required]
        public int TotalIdleMinutes { get; set; }

        [Required]
        public DateTime LastUpdated { get; set; }
    }
}
