using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace TicketDesk.Web.Client.Models
{
    public class LeaveApprovalStatusItem
    {
        public int Level { get; set; }
        public string ApproverRole { get; set; }
        public string ApproverName { get; set; }
        public string Status { get; set; }
        public DateTime? ActionDate { get; set; }
        public string Comments { get; set; }
        public bool IsCurrent { get; set; }
    }

    public class LeaveApplicationsViewModel
    {
        public long Id { get; set; }

        public string ApplicationNo { get; set; }

        [Required(ErrorMessage = "Employee Name is required.")]
        [Display(Name = "Employee Name")]
        public string EmployeeName { get; set; }

        [Display(Name = "Employee ID")]
        public string EmployeeId { get; set; }

        [Display(Name = "Department")]
        public long? DepartmentId { get; set; }

        [Display(Name = "Department Name")]
        public string DepartmentName { get; set; }

        [Display(Name = "Designation")]
        public string Designation { get; set; }

        [Display(Name = "Reporting Head")]
        public string ReportingHeadName { get; set; }

        [Display(Name = "Head of Department (HOD)")]
        public string HodName { get; set; }

        [Required(ErrorMessage = "Leave Reason is required.")]
        [Display(Name = "Leave Reason")]
        public string LeaveReason { get; set; }

        [Required(ErrorMessage = "From Date is required.")]
        [Display(Name = "From Date")]
        public DateTime? FromDate { get; set; }

        [Required(ErrorMessage = "To Date is required.")]
        [Display(Name = "To Date")]
        public DateTime? ToDate { get; set; }

        [Display(Name = "Total Days")]
        public decimal? TotalDays { get; set; }

        [Required(ErrorMessage = "Reason for Leave is required.")]
        [Display(Name = "Reason for Leave")]
        public string Reason { get; set; }

        [Display(Name = "Contact During Leave")]
        public string ContactDuringLeave { get; set; }

        public string Status { get; set; }

        public DateTime CreatedOn { get; set; }

        public DateTime? UpdatedOn { get; set; }

        public List<LeaveApprovalStatusItem> ApprovalStatusList { get; set; } = new List<LeaveApprovalStatusItem>();
    }

    public class LeaveApplicationsPageViewModel
    {
        // Form or selected application.
        public LeaveApplicationsViewModel Form { get; set; }

        // All previous applications by current user.
        public List<LeaveApplicationsViewModel> Applications { get; set; }
            = new List<LeaveApplicationsViewModel>();

        public bool IsHeadUser { get; set; }
        public bool IsHodUser { get; set; }
        public bool HasPendingApplication { get; set; }
        public string PendingApplicationNo { get; set; }

        /// <summary>When true, render only the history table (hide the apply form).</summary>
        public bool ShowHistoryOnly { get; set; }

        /// <summary>All employees leave records – populated only for Head / HOD in history view.</summary>
        public List<LeaveApprovalViewModel> AllEmployeesLeaveHistory { get; set; }
    }
}