using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TicketDesk.Domain.Model
{
    [Table("UserIdleLogs")]
    public class UserIdleLog
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [StringLength(128)]
        public string UserId { get; set; }

        [Required]
        public DateTime IdleStartDate { get; set; }

        [Required]
        public DateTime IdleEndDate { get; set; }

        [Required]
        public int IdleMinutes { get; set; }

        [Required]
        [Column(TypeName = "date")]
        public DateTime LogDate { get; set; }

        [Required]
        public DateTime CreatedDate { get; set; }
    }
}
