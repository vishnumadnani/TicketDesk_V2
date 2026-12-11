using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TicketDesk.Domain.Model
{
    [Table("tblNotification")]
    public class Notification
    {
        [Key]
        public int NotificationID { get; set; }

        [Required]
        public int TicketID { get; set; }

        [ForeignKey("TicketID")]
        public virtual Ticket Ticket { get; set; }

        [Required]
        [StringLength(256)]
        public string UserID { get; set; }

        [StringLength(100)]
        public string UserName { get; set; }

        public string NotiDescription { get; set; }

        [Required]
        public DateTime NotificationDate { get; set; }

        [Required]
        public int IsRead { get; set; }
    }
}
