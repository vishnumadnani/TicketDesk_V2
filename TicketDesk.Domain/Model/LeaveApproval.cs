using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TicketDesk.Domain.Model
{
    [Table("LeaveApprovals")]
    public class LeaveApproval
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        [Column("id")]
        public long Id { get; set; }

        /// <summary>FK to LeaveApplications.Id</summary>
        [Required]
        [Column("leave_application_id")]
        public long LeaveApplicationId { get; set; }

        /// <summary>Stored as VARCHAR in database</summary>
        [Column("approval_level")]
        public string ApprovalLevelString { get; set; }

        [NotMapped]
        public int ApprovalLevel
        {
            get
            {
                int val;
                return int.TryParse(ApprovalLevelString, out val) ? val : 0;
            }
            set
            {
                ApprovalLevelString = value.ToString();
            }
        }


        [Required]
        [MaxLength(450)]
        [Column("approver_id")]
        public string ApproverId { get; set; }

        [Required]
        [MaxLength(200)]
        [Column("approver_name")]
        public string ApproverName { get; set; }

        /// <summary>Action taken: "Approved" or "Rejected"</summary>
        [Required]
        [MaxLength(20)]
        [Column("action")]
        public string Action { get; set; }

        [MaxLength(2000)]
        [Column("comments")]
        public string Comments { get; set; }

        /// <summary>Null until action is taken</summary>
        [Column("action_date")]
        public DateTime? ActionDate { get; set; }

        [Column("created_at")]
        public DateTime CreatedAt { get; set; }

        // Navigation property
        [ForeignKey("LeaveApplicationId")]
        public virtual LeaveApplication LeaveApplication { get; set; }

    }
}
