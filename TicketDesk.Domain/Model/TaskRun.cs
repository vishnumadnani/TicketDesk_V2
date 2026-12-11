using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TicketDesk.Domain.Model
{
    [Table("TaskRuns")]
    public class TaskRun
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int TicketId { get; set; }

        [ForeignKey("TicketId")]
        public virtual Ticket Ticket { get; set; }

        [Required]
        public DateTime StartDateTime { get; set; }

        public DateTime? StopDateTime { get; set; }

        [Required]
        [StringLength(50)]
        public string Status { get; set; }

        public string StopRemark { get; set; }

        [Required]
        [StringLength(128)]
        public string StartedBy { get; set; }

        [StringLength(128)]
        public string StoppedBy { get; set; }

        [Required]
        public DateTime CreatedDate { get; set; }
    }
}
