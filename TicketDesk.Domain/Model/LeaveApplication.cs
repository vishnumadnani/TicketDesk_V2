using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TicketDesk.Domain.Model
{
    [Table("LeaveApplications")]
    public class LeaveApplication
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        [Column("id")]
        public long Id { get; set; }

        [Required]
        [MaxLength(100)]
        [Column("employee_id")]
        public string EmployeeId { get; set; }

        [Required]
        [MaxLength(200)]
        [Column("employee_name")]
        public string EmployeeName { get; set; }

        /// <summary>Nullable: department numeric id (optional mapping)</summary>
        [Column("department_id")]
        public long? DepartmentId { get; set; }

        /// <summary>Department name not present in physical table, computed in memory</summary>
        [NotMapped]
        public string DepartmentName { get; set; }

        [Required]
        [MaxLength(100)]
        [Column("leave_reason")]
        public string LeaveReason { get; set; }

        [Required]
        [Column("from_date", TypeName = "date")]
        public DateTime FromDate { get; set; }

        [Required]
        [Column("to_date", TypeName = "date")]
        public DateTime ToDate { get; set; }

        /// <summary>Inclusive day count: (ToDate - FromDate).Days + 1</summary>
        [Required]
        [Column("total_days")]
        public decimal TotalDays { get; set; }

        [MaxLength(2000)]
        [Column("reason")]
        public string Reason { get; set; }

        [MaxLength(200)]
        [Column("contact_during_leave")]
        public string ContactDuringLeave { get; set; }

        /// <summary>
        /// State machine values:
        ///   Pending | HOD Approved | Approved | Rejected by HOD | Rejected by Head
        /// </summary>
        [Required]
        [MaxLength(50)]
        [Column("status")]
        public string Status { get; set; }

        [Column("createdOn")]
        public DateTime CreatedOn { get; set; }

        [Column("updatedOn")]
        public DateTime? UpdatedOn { get; set; }
    }
}