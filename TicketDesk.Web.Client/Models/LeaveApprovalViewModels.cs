using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace TicketDesk.Web.Client.Models
{
    public class LeaveApprovalViewModel
    {
        public long Id { get; set; }

        public long LeaveApplicationId { get; set; }

        public string ApplicationNo { get; set; }

        public string EmployeeId { get; set; }

        public string EmployeeName { get; set; }

        public long? DepartmentId { get; set; }

        public string DepartmentName { get; set; }

        public string Designation { get; set; }

        public string ReportingHeadName { get; set; }

        public string HodName { get; set; }

        public string LeaveReason { get; set; }

        public DateTime? FromDate { get; set; }

        public DateTime? ToDate { get; set; }

        public decimal? TotalDays { get; set; }

        public string Reason { get; set; }

        public string ContactDuringLeave { get; set; }

        public string ApplicationStatus { get; set; }

        public int ApprovalLevel { get; set; }

        public string ApproverId { get; set; }

        public string ApproverName { get; set; }

        public string Action { get; set; }

        public string Comments { get; set; }

        public DateTime? ActionDate { get; set; }

        public DateTime? CreatedAt { get; set; }

        public List<LeaveApprovalStatusItem> History { get; set; } = new List<LeaveApprovalStatusItem>();
    }

    public class LeaveApprovalPageViewModel
    {
        public string CurrentUserId { get; set; }

        public string CurrentUserName { get; set; }

        public string CurrentRole { get; set; }

        public int CurrentApprovalLevel { get; set; }

        public string SelectedStatus { get; set; }

        public List<LeaveApprovalViewModel> Applications { get; set; }

        // All employees leave history (approved, rejected, pending, etc.) for HOD / Head overview
        public List<LeaveApprovalViewModel> AllEmployeesLeaveHistory { get; set; } = new List<LeaveApprovalViewModel>();

        // Selected application currently being reviewed (null if on list view)
        public LeaveApprovalViewModel SelectedApplication { get; set; }

        public LeaveApprovalPageViewModel()
        {
            Applications = new List<LeaveApprovalViewModel>();
            AllEmployeesLeaveHistory = new List<LeaveApprovalViewModel>();
        }
    }

    public class LeaveApprovalActionViewModel
    {
        [Required]
        public long LeaveApplicationId { get; set; }

        [Required]
        public string Action { get; set; }

        [StringLength(2000)]
        public string Comments { get; set; }

        public DateTime? FromDate { get; set; }

        public DateTime? ToDate { get; set; }

        public decimal? TotalDays { get; set; }
    }
}