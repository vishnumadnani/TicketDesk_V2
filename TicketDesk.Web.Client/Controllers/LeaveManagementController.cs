using Microsoft.AspNet.Identity;
using Microsoft.AspNet.SignalR;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;
using TicketDesk.Domain;
using TicketDesk.Domain.Model;
using TicketDesk.Web.Client.Infrastructure.PushNotifications;
using TicketDesk.Web.Client.Models;
using TicketDesk.Web.Identity;
using TicketDesk.Web.Identity.Model;

namespace TicketDesk.Web.Client.Controllers
{
    // [System.Web.Mvc.Authorize]
    [RoutePrefix("leave")]
    public class LeaveManagementController : Controller
    {
        private TdDomainContext _domainContext;
        private TdIdentityContext _identityContext;

        protected TdDomainContext DomainContext => _domainContext ?? (_domainContext = new TdDomainContext());
        protected TdIdentityContext IdentityContext => _identityContext ?? (_identityContext = new TdIdentityContext());

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _domainContext?.Dispose();
                _identityContext?.Dispose();
            }
            base.Dispose(disposing);
        }

        // ============================================================
        // USER & HIERARCHY RESOLUTION
        // ============================================================

        private class UserHierarchyProfile
        {
            public string UserId { get; set; }
            public string UserName { get; set; }
            public string DisplayName { get; set; }
            public string Designation { get; set; }
            public string DepartmentName { get; set; }
            public int? DepartmentId { get; set; }
            public string HeadUserId { get; set; }
            public string HeadName { get; set; }
            public string HodUserId { get; set; }
            public string HodName { get; set; }
            public bool IsHead { get; set; }
            public bool IsHod { get; set; }
            public int ApprovalLevel => IsHod ? 2 : (IsHead ? 1 : 0);
        }

        private bool IsUserAdmin(TicketDeskUser user)
        {
            if (user == null) return false;

            if (string.Equals(user.UserName, "admin", StringComparison.OrdinalIgnoreCase))
                return true;

            if (User != null && (User.IsInRole("Administrator") || User.IsInRole("tdAdministrators") || User.IsInRole("Admin")))
                return true;

            if (user.Roles != null && user.Roles.Any())
            {
                var adminRoleIds = IdentityContext.Roles
                    .Where(r => r.Name == "Administrator" || r.Name == "tdAdministrators" || r.Name == "Admin")
                    .Select(r => r.Id)
                    .ToList();
                if (adminRoleIds.Any() && user.Roles.Any(ur => adminRoleIds.Contains(ur.RoleId)))
                {
                    return true;
                }
            }

            return false;
        }

        private UserHierarchyProfile GetCurrentUserProfile()
        {
            string currentUserId = User.Identity.GetUserId();
            string currentUserName = User.Identity.Name;

            var user = IdentityContext.Users.FirstOrDefault(u => u.Id == currentUserId || u.UserName == currentUserName);
            if (user == null)
            {
                return new UserHierarchyProfile
                {
                    UserId = currentUserId ?? currentUserName,
                    UserName = currentUserName,
                    DisplayName = currentUserName,
                    Designation = "Employee",
                    DepartmentName = "General",
                    IsHead = false,
                    IsHod = false
                };
            }

            string desig = (user.DesignationName ?? "").Trim();
            bool hasHodDesignation = string.Equals(desig, "HOD", StringComparison.OrdinalIgnoreCase);
            bool hasHeadDesignation = string.Equals(desig, "HEAD", StringComparison.OrdinalIgnoreCase);
            bool isAdmin = IsUserAdmin(user);

            bool isAssignedHod = IdentityContext.Users.Any(u => u.HodUserId == user.Id);
            bool isAssignedHead = IdentityContext.Users.Any(u => u.HeadUserId == user.Id);

            bool isHod = hasHodDesignation || isAdmin || isAssignedHod;
            bool isHead = hasHeadDesignation || isAssignedHead;

            string headName = "Not Assigned";
            string headUserId = user.HeadUserId;
            if (!string.IsNullOrEmpty(headUserId))
            {
                var headUser = IdentityContext.Users.FirstOrDefault(u => u.Id == headUserId);
                if (headUser != null)
                {
                    headName = !string.IsNullOrEmpty(headUser.DisplayName) ? headUser.DisplayName : headUser.UserName;
                }
            }
            else if (!isHead && !isHod)
            {
                var fallbackHead = IdentityContext.Users.FirstOrDefault(u => u.DesignationName == "HEAD" && u.Id != user.Id);
                if (fallbackHead != null)
                {
                    headUserId = fallbackHead.Id;
                    headName = !string.IsNullOrEmpty(fallbackHead.DisplayName) ? fallbackHead.DisplayName : fallbackHead.UserName;
                }
            }

            string hodName = "Not Assigned";
            string hodUserId = user.HodUserId;
            if (!string.IsNullOrEmpty(hodUserId))
            {
                var hodUser = IdentityContext.Users.FirstOrDefault(u => u.Id == hodUserId);
                if (hodUser != null)
                {
                    hodName = !string.IsNullOrEmpty(hodUser.DisplayName) ? hodUser.DisplayName : hodUser.UserName;
                }
            }
            else
            {
                var fallbackHod = IdentityContext.Users.FirstOrDefault(u => u.DesignationName == "HOD" || u.UserName == "admin");
                if (fallbackHod != null && fallbackHod.Id != user.Id)
                {
                    hodUserId = fallbackHod.Id;
                    hodName = !string.IsNullOrEmpty(fallbackHod.DisplayName) ? fallbackHod.DisplayName : fallbackHod.UserName;
                }
            }

            return new UserHierarchyProfile
            {
                UserId = user.Id,
                UserName = user.UserName,
                DisplayName = !string.IsNullOrEmpty(user.DisplayName) ? user.DisplayName : user.UserName,
                Designation = !string.IsNullOrEmpty(desig) ? desig : (isHod ? "HOD" : (isHead ? "HEAD" : "Employee")),
                DepartmentName = "IT Software",
                DepartmentId = 1,
                HeadUserId = headUserId,
                HeadName = headName,
                HodUserId = hodUserId,
                HodName = hodName,
                IsHead = isHead,
                IsHod = isHod
            };
        }

        private UserHierarchyProfile GetUserProfileById(string userId, string fallbackName = null)
        {
            if (string.IsNullOrEmpty(userId))
            {
                return new UserHierarchyProfile
                {
                    UserId = userId,
                    DisplayName = fallbackName ?? "Employee",
                    Designation = "Employee",
                    DepartmentName = "General"
                };
            }

            var user = IdentityContext.Users.FirstOrDefault(u => u.Id == userId || u.UserName == userId);
            if (user == null)
            {
                return new UserHierarchyProfile
                {
                    UserId = userId,
                    DisplayName = fallbackName ?? userId,
                    Designation = "Employee",
                    DepartmentName = "General"
                };
            }

            string headName = "Not Assigned";
            string headUserId = user.HeadUserId;
            if (!string.IsNullOrEmpty(headUserId))
            {
                var headUser = IdentityContext.Users.FirstOrDefault(u => u.Id == headUserId);
                if (headUser != null)
                {
                    headName = !string.IsNullOrEmpty(headUser.DisplayName) ? headUser.DisplayName : headUser.UserName;
                }
            }
            else
            {
                var fallbackHead = IdentityContext.Users.FirstOrDefault(u => u.DesignationName == "HEAD" && u.Id != user.Id);
                if (fallbackHead != null)
                {
                    headUserId = fallbackHead.Id;
                    headName = !string.IsNullOrEmpty(fallbackHead.DisplayName) ? fallbackHead.DisplayName : fallbackHead.UserName;
                }
            }

            string hodName = "Not Assigned";
            string hodUserId = user.HodUserId;
            if (!string.IsNullOrEmpty(hodUserId))
            {
                var hodUser = IdentityContext.Users.FirstOrDefault(u => u.Id == hodUserId);
                if (hodUser != null)
                {
                    hodName = !string.IsNullOrEmpty(hodUser.DisplayName) ? hodUser.DisplayName : hodUser.UserName;
                }
            }
            else
            {
                var fallbackHod = IdentityContext.Users.FirstOrDefault(u => (u.DesignationName == "HOD" || u.UserName == "admin") && u.Id != user.Id);
                if (fallbackHod != null)
                {
                    hodUserId = fallbackHod.Id;
                    hodName = !string.IsNullOrEmpty(fallbackHod.DisplayName) ? fallbackHod.DisplayName : fallbackHod.UserName;
                }
            }

            string desig = (user.DesignationName ?? "").Trim();
            bool hasHodDesignation = string.Equals(desig, "HOD", StringComparison.OrdinalIgnoreCase);
            bool hasHeadDesignation = string.Equals(desig, "HEAD", StringComparison.OrdinalIgnoreCase);
            bool isAdmin = IsUserAdmin(user);

            bool isAssignedHod = IdentityContext.Users.Any(u => u.HodUserId == user.Id);
            bool isAssignedHead = IdentityContext.Users.Any(u => u.HeadUserId == user.Id);

            bool isHod = hasHodDesignation || isAdmin || isAssignedHod;
            bool isHead = hasHeadDesignation || isAssignedHead;

            return new UserHierarchyProfile
            {
                UserId = user.Id,
                UserName = user.UserName,
                DisplayName = !string.IsNullOrEmpty(user.DisplayName) ? user.DisplayName : user.UserName,
                Designation = !string.IsNullOrEmpty(desig) ? desig : (isHod ? "HOD" : (isHead ? "HEAD" : "Employee")),
                DepartmentName = "IT Software",
                DepartmentId = 1,
                HeadUserId = headUserId,
                HeadName = headName,
                HodUserId = hodUserId,
                HodName = hodName,
                IsHead = isHead,
                IsHod = isHod
            };
        }

        public static int GetPendingCount(string currentUserId, string currentUserName)
        {
            if (string.IsNullOrEmpty(currentUserId) && string.IsNullOrEmpty(currentUserName))
                return 0;

            try
            {
                using (var db = new TdDomainContext())
                using (var idDb = new TdIdentityContext())
                {
                    var user = idDb.Users.FirstOrDefault(u => u.Id == currentUserId || u.UserName == currentUserName);
                    if (user == null) return 0;

                    string desig = (user.DesignationName ?? "").Trim();
                    bool hasHodDesignation = string.Equals(desig, "HOD", StringComparison.OrdinalIgnoreCase);
                    bool hasHeadDesignation = string.Equals(desig, "HEAD", StringComparison.OrdinalIgnoreCase);
                    bool isAdmin = string.Equals(user.UserName, "admin", StringComparison.OrdinalIgnoreCase);
                    //TODO : Added By Vishnu 08-10-2026
                    if (!isAdmin)
                    {
                        var adminRoleIds = idDb.Roles
                            .Where(r => r.Name == "Administrator" || r.Name == "tdAdministrators" || r.Name == "Admin")
                            .Select(r => r.Id)
                            .ToList();
                        if (adminRoleIds.Any() && user.Roles.Any(ur => adminRoleIds.Contains(ur.RoleId)))
                        {
                            isAdmin = true;
                        }
                    }

                    bool isAssignedHod = idDb.Users.Any(u => u.HodUserId == user.Id);
                    bool isAssignedHead = idDb.Users.Any(u => u.HeadUserId == user.Id);

                    bool isHod = hasHodDesignation || isAdmin || isAssignedHod;
                    bool isHead = hasHeadDesignation || isAssignedHead;

                    if (!isHead && !isHod && !isAdmin) return 0;

                    var assignedSubordinateIds = idDb.Users
                        .Where(u => u.HeadUserId == user.Id || u.HodUserId == user.Id)
                        .Select(u => u.Id)
                        .ToList();

                    if (isAdmin)
                    {
                        return db.LeaveApplications.Count(a => a.Status != null && a.Status.StartsWith("Pending"));
                    }

                    if (assignedSubordinateIds.Any())
                    {
                        return db.LeaveApplications.Count(a =>
                            a.EmployeeId != user.Id &&
                            assignedSubordinateIds.Contains(a.EmployeeId) &&
                            a.Status != null && a.Status.StartsWith("Pending"));
                    }
                    else
                    {
                        return db.LeaveApplications.Count(a =>
                            a.EmployeeId != user.Id &&
                            a.Status != null && a.Status.StartsWith("Pending"));
                    }
                }
            }
            catch
            {
                return 0;
            }
        }

        // ============================================================
        // LEAVE NOTIFICATIONS (DATABASE + SIGNALR PUSH)
        // ============================================================

        private void SendLeaveNotification(string recipientUserIdOrRole, string actorDisplayName, string title, string description, long leaveAppId)
        {
            try
            {
                // Resolve recipient user
                string targetUserId = null;
                string targetUserName = null;

                if (!string.IsNullOrWhiteSpace(recipientUserIdOrRole))
                {
                    var user = IdentityContext.Users.FirstOrDefault(u => u.Id == recipientUserIdOrRole || u.UserName == recipientUserIdOrRole || u.DisplayName == recipientUserIdOrRole);
                    if (user != null)
                    {
                        targetUserId = user.Id;
                        targetUserName = user.UserName;
                    }
                    else if (string.Equals(recipientUserIdOrRole, "HEAD", StringComparison.OrdinalIgnoreCase))
                    {
                        var headUser = IdentityContext.Users.FirstOrDefault(u => u.DesignationName == "HEAD");
                        if (headUser != null)
                        {
                            targetUserId = headUser.Id;
                            targetUserName = headUser.UserName;
                        }
                    }
                    else if (string.Equals(recipientUserIdOrRole, "HOD", StringComparison.OrdinalIgnoreCase) || string.Equals(recipientUserIdOrRole, "admin", StringComparison.OrdinalIgnoreCase))
                    {
                        var hodUser = IdentityContext.Users.FirstOrDefault(u => u.DesignationName == "HOD" || u.UserName == "admin");
                        if (hodUser != null)
                        {
                            targetUserId = hodUser.Id;
                            targetUserName = hodUser.UserName;
                        }
                    }
                    else
                    {
                        // Match by partial DisplayName or UserName
                        var matchedUser = IdentityContext.Users.FirstOrDefault(u => (u.DisplayName != null && u.DisplayName.Contains(recipientUserIdOrRole)) || (u.UserName != null && u.UserName.Contains(recipientUserIdOrRole)));
                        if (matchedUser != null)
                        {
                            targetUserId = matchedUser.Id;
                            targetUserName = matchedUser.UserName;
                        }
                        else
                        {
                            targetUserId = recipientUserIdOrRole;
                            targetUserName = recipientUserIdOrRole;
                        }
                    }
                }
                else
                {
                    // Fallback to Head
                    var fallbackHead = IdentityContext.Users.FirstOrDefault(u => u.DesignationName == "HEAD");
                    if (fallbackHead != null)
                    {
                        targetUserId = fallbackHead.Id;
                        targetUserName = fallbackHead.UserName;
                    }
                }

                if (string.IsNullOrWhiteSpace(targetUserId))
                    return;

                // 1. Get a valid Ticket ID for foreign key constraint compatibility
                int refTicketId = 0;
                try
                {
                    refTicketId = DomainContext.Tickets.Select(t => t.TicketId).FirstOrDefault();
                }
                catch { }

                // 2. Insert record into tblNotification (formatted as [LV-appId] title - description)
                var formattedDesc = $"[LV-{leaveAppId}] {title} - {description}";
                var noti = new Notification
                {
                    TicketID = refTicketId,
                    UserID = targetUserId,
                    UserName = actorDisplayName ?? "System",
                    NotiDescription = formattedDesc,
                    NotificationDate = DateTime.Now,
                    IsRead = 0
                };
                DomainContext.Notifications.Add(noti);
                DomainContext.SaveChanges();

                // 3. Real-time push via SignalR Hub to recipient's active browser session (notifying both ID and UserName)
                var hubContext = GlobalHost.ConnectionManager.GetHubContext<TicketNotificationHub>();
                if (hubContext != null)
                {
                    hubContext.Clients.User(targetUserId).notifyNewEvent(
                        title,
                        (actorDisplayName ?? "Leave Management") + ": " + description,
                        0 // TicketID 0 denotes Leave Management to client scripts
                    );

                    if (!string.IsNullOrEmpty(targetUserName) && targetUserName != targetUserId)
                    {
                        hubContext.Clients.User(targetUserName).notifyNewEvent(
                            title,
                            (actorDisplayName ?? "Leave Management") + ": " + description,
                            0
                        );
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("SendLeaveNotification error: " + ex);
            }
        }

        // ============================================================
        // LIVE APPROVAL STATUS GENERATOR
        // ============================================================

        private List<LeaveApprovalStatusItem> BuildApprovalStatusTimeline(LeaveApplication app, UserHierarchyProfile profile)
        {
            var timeline = new List<LeaveApprovalStatusItem>();
            var history = DomainContext.LeaveApprovals
                .Where(a => a.LeaveApplicationId == app.Id)
                .OrderBy(a => a.ApprovalLevelString)
                .ThenBy(a => a.Id)
                .ToList();

            // 1. User Submitter Level
            var submitRecord = history.LastOrDefault(h => h.ApprovalLevel == 0);
            timeline.Add(new LeaveApprovalStatusItem
            {
                Level = 1,
                ApproverRole = "User",
                ApproverName = app.EmployeeName,
                Status = submitRecord != null && submitRecord.Action == "Resubmitted" ? "Resubmitted" : "Submitted",
                ActionDate = submitRecord?.ActionDate ?? app.CreatedOn,
                Comments = submitRecord?.Comments ?? "Leave application submitted",
                IsCurrent = false
            });

            bool isApplicantHead = string.Equals(profile.Designation, "HEAD", StringComparison.OrdinalIgnoreCase);
            bool hasReportingHead = !isApplicantHead
                                    && !string.IsNullOrEmpty(profile.HeadUserId)
                                    && profile.HeadUserId != profile.UserId
                                    && !string.Equals(profile.HeadName, "Not Assigned", StringComparison.OrdinalIgnoreCase);

            // 2. Head Level (Only included if applicant has an assigned Head)
            if (hasReportingHead)
            {
                var headRecord = history.LastOrDefault(h => h.ApprovalLevel == 1);
                string headStatus = "Pending";
                DateTime? headDate = null;
                string headComments = "Waiting for Head approval";
                bool isHeadCurrent = false;

                string currentStatus = app.Status ?? "";

                if (currentStatus == "Pending Head Approval" || currentStatus == "Pending")
                {
                    headStatus = "Pending";
                    isHeadCurrent = true;
                }
                else if (headRecord != null)
                {
                    headStatus = (headRecord.Action == "Bypassed" && currentStatus == "Approved") ? "Approved" : headRecord.Action;
                    headDate = headRecord.ActionDate ?? headRecord.CreatedAt;
                    headComments = !string.IsNullOrWhiteSpace(headRecord.Comments) ? headRecord.Comments : "Action taken by Head";
                }
                else if (currentStatus == "Approved")
                {
                    headStatus = "Approved";
                    headDate = app.UpdatedOn ?? app.CreatedOn;
                    headComments = "Directly approved by HOD";
                }
                else if (currentStatus.StartsWith("Rejected by Head"))
                {
                    headStatus = "Rejected";
                }

                timeline.Add(new LeaveApprovalStatusItem
                {
                    Level = 2,
                    ApproverRole = "Head",
                    ApproverName = !string.IsNullOrEmpty(profile.HeadName) ? profile.HeadName : "Department Head",
                    Status = headStatus,
                    ActionDate = headDate,
                    Comments = headComments,
                    IsCurrent = isHeadCurrent
                });
            }

            // HOD Level (Level 2 if no Head, Level 3 if Head exists)
            int hodLevel = hasReportingHead ? 3 : 2;
            var hodRecord = history.LastOrDefault(h => h.ApprovalLevel == 2);
            string hodStatus = "Pending";
            DateTime? hodDate = null;
            string hodComments = "Waiting for HOD approval";
            bool isHodCurrent = false;

            string hodAppStatus = app.Status ?? "";

            if (hodAppStatus == "Pending HOD Approval")
            {
                hodStatus = "Pending";
                isHodCurrent = true;
            }
            else if (hodAppStatus == "Pending Head Approval" || hodAppStatus == "Pending")
            {
                hodStatus = "Pending";
                hodComments = hasReportingHead ? "Waiting for Head review" : "Waiting for HOD approval";
            }
            else if (hodRecord != null)
            {
                hodStatus = hodRecord.Action;
                hodDate = hodRecord.ActionDate ?? hodRecord.CreatedAt;
                hodComments = !string.IsNullOrWhiteSpace(hodRecord.Comments) ? hodRecord.Comments : "Action taken by HOD";
            }
            else if (hodAppStatus == "Approved")
            {
                hodStatus = "Approved";
                hodDate = app.UpdatedOn ?? app.CreatedOn;
                hodComments = "Final approval granted by HOD";
            }
            else if (hodAppStatus.StartsWith("Rejected by HOD"))
            {
                hodStatus = "Rejected";
            }
            else if (hodAppStatus.StartsWith("Rejected by Head"))
            {
                hodStatus = "Cancelled";
                hodComments = "Rejected at Head level";
            }

            timeline.Add(new LeaveApprovalStatusItem
            {
                Level = hodLevel,
                ApproverRole = "HOD",
                ApproverName = !string.IsNullOrEmpty(profile.HodName) ? profile.HodName : "Head of Department",
                Status = hodStatus,
                ActionDate = hodDate,
                Comments = hodComments,
                IsCurrent = isHodCurrent
            });

            return timeline;
        }

        private List<LeaveApprovalStatusItem> BuildDraftStatusTimeline(UserHierarchyProfile profile)
        {
            bool hasReportingHead = !string.IsNullOrEmpty(profile.HeadUserId)
                                    && profile.HeadUserId != profile.UserId
                                    && !string.Equals(profile.Designation, "HEAD", StringComparison.OrdinalIgnoreCase)
                                    && !string.Equals(profile.HeadName, "Not Assigned", StringComparison.OrdinalIgnoreCase);

            var list = new List<LeaveApprovalStatusItem>
            {
                new LeaveApprovalStatusItem
                {
                    Level = 1,
                    ApproverRole = "User",
                    ApproverName = profile.DisplayName,
                    Status = "Draft",
                    ActionDate = DateTime.Now,
                    Comments = "Draft leave request (Not yet submitted)",
                    IsCurrent = true
                }
            };

            if (hasReportingHead)
            {
                list.Add(new LeaveApprovalStatusItem
                {
                    Level = 2,
                    ApproverRole = "Head",
                    ApproverName = !string.IsNullOrEmpty(profile.HeadName) ? profile.HeadName : "Department Head",
                    Status = "Pending",
                    ActionDate = null,
                    Comments = "Waiting for Head review upon submission",
                    IsCurrent = false
                });
            }

            list.Add(new LeaveApprovalStatusItem
            {
                Level = hasReportingHead ? 3 : 2,
                ApproverRole = "HOD",
                ApproverName = !string.IsNullOrEmpty(profile.HodName) ? profile.HodName : "Head of Department",
                Status = "Pending",
                ActionDate = null,
                Comments = "Waiting for HOD review upon submission",
                IsCurrent = false
            });

            return list;
        }

        // ============================================================
        // USER LEAVE VIEW ACTIONS
        // ============================================================

        [HttpGet]
        [Route("LeaveApplications")]
        public ActionResult LeaveApplications()
        {
            var profile = GetCurrentUserProfile();

            var formModel = new LeaveApplicationsViewModel
            {
                EmployeeId = profile.UserId,
                EmployeeName = profile.DisplayName,
                DepartmentId = profile.DepartmentId,
                DepartmentName = profile.DepartmentName,
                Designation = profile.Designation,
                ReportingHeadName = profile.HeadName,
                HodName = profile.HodName,
                ApprovalStatusList = BuildDraftStatusTimeline(profile)
            };

            var previousApplications = DomainContext.LeaveApplications
                .Where(a => a.EmployeeId == profile.UserId || a.EmployeeName == profile.DisplayName || a.EmployeeName == profile.UserName)
                .OrderByDescending(a => a.Id)
                .Take(25)
                .ToList()
                .Select(a => MapToViewModel(a, profile))
                .ToList();

            var pendingApp = previousApplications.FirstOrDefault(a => a.Status != null && (a.Status.StartsWith("Pending") || a.Status == "Pending"));

            var pageModel = new LeaveApplicationsPageViewModel
            {
                Form = formModel,
                Applications = previousApplications,
                IsHeadUser = profile.IsHead,
                IsHodUser = profile.IsHod,
                HasPendingApplication = pendingApp != null,
                PendingApplicationNo = pendingApp?.ApplicationNo
            };

            return View("LeaveApplications", pageModel);
        }

        [HttpGet]
        [Route("NewApplication")]
        public ActionResult NewApplication()
        {
            return RedirectToAction("LeaveApplications");
        }

        // ============================================================
        // MY LEAVE HISTORY (history-only view for nav "My Leave History")
        // ============================================================

        [HttpGet]
        [Route("LeaveHistory")]
        public ActionResult LeaveHistory()
        {
            var profile = GetCurrentUserProfile();

            // Current user's own leave history
            var myApplications = DomainContext.LeaveApplications
                .Where(a => a.EmployeeId == profile.UserId || a.EmployeeName == profile.DisplayName || a.EmployeeName == profile.UserName)
                .OrderByDescending(a => a.Id)
                .Take(50)
                .ToList()
                .Select(a => MapToViewModel(a, profile))
                .ToList();

            var pendingApp = myApplications.FirstOrDefault(a => a.Status != null && (a.Status.StartsWith("Pending") || a.Status == "Pending"));

            // LeaveHistory action is strictly for the current user's personal leave records (My Leave History).
            // All employees leave review/overview is managed under LeaveApproval.
            List<LeaveApprovalViewModel> allEmployeesHistory = null;

            var formModel = new LeaveApplicationsViewModel
            {
                EmployeeId = profile.UserId,
                EmployeeName = profile.DisplayName,
                DepartmentId = profile.DepartmentId,
                DepartmentName = profile.DepartmentName,
                Designation = profile.Designation,
                ReportingHeadName = profile.HeadName,
                HodName = profile.HodName,
                ApprovalStatusList = new List<LeaveApprovalStatusItem>()
            };

            var pageModel = new LeaveApplicationsPageViewModel
            {
                Form = formModel,
                Applications = myApplications,
                IsHeadUser = profile.IsHead,
                IsHodUser = profile.IsHod,
                HasPendingApplication = pendingApp != null,
                PendingApplicationNo = pendingApp?.ApplicationNo,
                ShowHistoryOnly = true,
                AllEmployeesLeaveHistory = allEmployeesHistory
            };

            return View("LeaveApplications", pageModel);
        }

        [HttpGet]
        [Route("Details/{id}")]
        public ActionResult Details(long id)
        {
            var profile = GetCurrentUserProfile();
            var app = DomainContext.LeaveApplications.FirstOrDefault(a => a.Id == id);
            if (app == null)
            {
                return HttpNotFound();
            }

            var appProfile = GetUserProfileById(app.EmployeeId, app.EmployeeName);
            var formModel = MapToViewModel(app, appProfile);
            formModel.ApprovalStatusList = BuildApprovalStatusTimeline(app, appProfile);

            var previousApplications = DomainContext.LeaveApplications
                .Where(a => a.EmployeeId == profile.UserId || a.EmployeeName == profile.DisplayName || a.EmployeeName == profile.UserName)
                .OrderByDescending(a => a.Id)
                .Take(25)
                .ToList()
                .Select(a => MapToViewModel(a, profile))
                .ToList();

            var pendingApp = previousApplications.FirstOrDefault(a => a.Status != null && (a.Status.StartsWith("Pending") || a.Status == "Pending"));

            var pageModel = new LeaveApplicationsPageViewModel
            {
                Form = formModel,
                Applications = previousApplications,
                IsHeadUser = profile.IsHead,
                IsHodUser = profile.IsHod,
                HasPendingApplication = pendingApp != null,
                PendingApplicationNo = pendingApp?.ApplicationNo
            };

            return View("LeaveApplications", pageModel);
        }

        // ============================================================
        // APPLY FOR LEAVE (POST)
        // ============================================================

        [HttpPost]
        [Route("Apply")]
        [ValidateAntiForgeryToken]
        public ActionResult Apply([Bind(Prefix = "Form")] LeaveApplicationsViewModel formModel)
        {
            var profile = GetCurrentUserProfile();
            if (formModel == null)
            {
                formModel = new LeaveApplicationsViewModel();
            }

            formModel.EmployeeId = profile.UserId;
            formModel.EmployeeName = profile.DisplayName;
            formModel.DepartmentName = profile.DepartmentName;
            formModel.Designation = profile.Designation;
            formModel.ReportingHeadName = profile.HeadName;
            formModel.HodName = profile.HodName;

            // Determine if this is a resubmission of an existing rejected application
            LeaveApplication targetApp = null;
            bool isResubmit = false;

            if (formModel.Id > 0)
            {
                targetApp = DomainContext.LeaveApplications.FirstOrDefault(a => a.Id == formModel.Id);
                if (targetApp != null && (targetApp.Status.StartsWith("Reject") || targetApp.EmployeeId == profile.UserId))
                {
                    isResubmit = true;
                }
            }

            if (!formModel.FromDate.HasValue || !formModel.ToDate.HasValue)
            {
                ModelState.AddModelError("Form.FromDate", "Leave Date Range is required.");
            }
            else if (formModel.FromDate.Value.Date < DateTime.Today && !isResubmit)
            {
                ModelState.AddModelError("Form.FromDate", "You can't choose a previous date. Please select the current date or a later date.");
                TempData["ErrorMessage"] = "You can't choose a previous date. Please select the current date or a later date.";
            }
            else if (formModel.ToDate.Value.Date < formModel.FromDate.Value.Date)
            {
                ModelState.AddModelError("Form.ToDate", "To date cannot be earlier than From date.");
            }
            else if ((formModel.ToDate.Value.Date - formModel.FromDate.Value.Date).TotalDays + 1 > 10)
            {
                ModelState.AddModelError("Form.ToDate", "Leave Period cannot exceed 10 days.");
            }

            if (string.IsNullOrWhiteSpace(formModel.LeaveReason))
            {
                ModelState.AddModelError("Form.LeaveReason", "Leave Reason is required.");
            }

            if (string.IsNullOrWhiteSpace(formModel.Reason))
            {
                ModelState.AddModelError("Form.Reason", "Reason for leave is required.");
            }

            // Duplicate / Overlapping Date Check
            // Check if employee already has an active Approved or Pending leave application for the same date(s)
            if (formModel.FromDate.HasValue && formModel.ToDate.HasValue)
            {
                var fromDate = formModel.FromDate.Value.Date;
                var toDate = formModel.ToDate.Value.Date;
                long currentAppId = (isResubmit && targetApp != null) ? targetApp.Id : 0;

                bool hasOverlappingDate = DomainContext.LeaveApplications.Any(a =>
                    a.Id != currentAppId &&
                    (a.EmployeeId == profile.UserId || a.EmployeeName == profile.DisplayName || a.EmployeeName == profile.UserName) &&
                    (a.Status == "Approved" || a.Status.StartsWith("Pending") || a.Status == "Pending") &&
                    a.FromDate <= toDate && a.ToDate >= fromDate);

                if (hasOverlappingDate)
                {
                    ModelState.AddModelError("Form.FromDate", "You already have a leave application for the selected date(s).");
                    TempData["ErrorMessage"] = "You already have a leave application for the selected date(s).";
                }
            }

            if (!ModelState.IsValid)
            {
                formModel.ApprovalStatusList = BuildDraftStatusTimeline(profile);
                if (TempData["ErrorMessage"] == null)
                {
                    TempData["ErrorMessage"] = "Please check all required fields and dates.";
                }

                var prev = DomainContext.LeaveApplications
                    .Where(a => a.EmployeeId == profile.UserId || a.EmployeeName == profile.DisplayName || a.EmployeeName == profile.UserName)
                    .OrderByDescending(a => a.Id)
                    .Take(25)
                    .ToList()
                    .Select(a => MapToViewModel(a, profile))
                    .ToList();

                var currentPendingApp = prev.FirstOrDefault(a => a.Status != null && (a.Status.StartsWith("Pending") || a.Status == "Pending"));

                return View("LeaveApplications", new LeaveApplicationsPageViewModel
                {
                    Form = formModel,
                    Applications = prev,
                    IsHeadUser = profile.IsHead,
                    IsHodUser = profile.IsHod,
                    HasPendingApplication = currentPendingApp != null,
                    PendingApplicationNo = currentPendingApp?.ApplicationNo
                });
            }

            formModel.TotalDays = (decimal)((formModel.ToDate.Value.Date - formModel.FromDate.Value.Date).Days + 1);

            // Determine initial workflow status:
            // If the applicant has an assigned Head above them, always route to Pending Head Approval first.
            // Only route directly to HOD if applicant has no assigned Head or applicant is designated as HEAD.
            bool hasReportingHead = !string.IsNullOrEmpty(profile.HeadUserId)
                                    && profile.HeadUserId != profile.UserId
                                    && !string.Equals(profile.Designation, "HEAD", StringComparison.OrdinalIgnoreCase);

            string initialStatus = hasReportingHead
                ? "Pending Head Approval"
                : "Pending HOD Approval";

            try
            {
                if (isResubmit && targetApp != null)
                {
                    targetApp.LeaveReason = formModel.LeaveReason;
                    targetApp.FromDate = formModel.FromDate.Value.Date;
                    targetApp.ToDate = formModel.ToDate.Value.Date;
                    targetApp.TotalDays = formModel.TotalDays.Value;
                    targetApp.Reason = formModel.Reason;
                    targetApp.ContactDuringLeave = formModel.ContactDuringLeave;
                    targetApp.Status = initialStatus;
                    targetApp.UpdatedOn = DateTime.Now;

                    // Determine which authority rejected the application (Head or HOD)
                    string rejectedByAuthority = "Head or HOD";
                    var lastRejectLog = DomainContext.LeaveApprovals
                        .Where(l => l.LeaveApplicationId == targetApp.Id && (l.Action.Contains("Reject") || l.Action.Contains("Rejected")))
                        .OrderByDescending(l => l.Id)
                        .FirstOrDefault();

                    if (lastRejectLog != null && !string.IsNullOrEmpty(lastRejectLog.ApproverName))
                    {
                        string roleStr = lastRejectLog.ApprovalLevel == 2 ? "HOD" : "Head";
                        rejectedByAuthority = roleStr + " (" + lastRejectLog.ApproverName + ")";
                    }
                    else if (targetApp.Status.Contains("HOD"))
                    {
                        rejectedByAuthority = "HOD" + (!string.IsNullOrEmpty(profile.HodName) ? " (" + profile.HodName + ")" : "");
                    }
                    else if (targetApp.Status.Contains("Head"))
                    {
                        rejectedByAuthority = "Head" + (!string.IsNullOrEmpty(profile.HeadName) ? " (" + profile.HeadName + ")" : "");
                    }

                    var resubmitLog = new LeaveApproval
                    {
                        LeaveApplicationId = targetApp.Id,
                        ApprovalLevel = 0,
                        ApproverId = profile.UserId,
                        ApproverName = profile.DisplayName,
                        Action = "Resubmitted",
                        Comments = "Leave application resubmitted after rejection by " + rejectedByAuthority,
                        ActionDate = DateTime.Now,
                        CreatedAt = DateTime.Now
                    };
                    DomainContext.LeaveApprovals.Add(resubmitLog);
                    DomainContext.SaveChanges();

                    // Notify Head (or HOD if applicant has no reporting Head)
                    string resubmitTargetUserId = hasReportingHead
                        ? profile.HeadUserId
                        : (!string.IsNullOrEmpty(profile.HodUserId) ? profile.HodUserId : "HOD");
                    string resubmitAppNo = "LV-" + targetApp.CreatedOn.Year + "-" + targetApp.Id.ToString("D5");
                    SendLeaveNotification(
                        resubmitTargetUserId,
                        profile.DisplayName,
                        "Leave Resubmitted (" + resubmitAppNo + ")",
                        $"{profile.DisplayName} resubmitted leave application for {targetApp.LeaveReason} ({targetApp.TotalDays:0} days)",
                        targetApp.Id
                    );

                    TempData["SuccessMessage"] = "Leave application #" + targetApp.Id + " has been updated and resubmitted successfully. It is now awaiting approval.";
                    return RedirectToAction("LeaveApplications");
                }
                else
                {
                    var newApp = new LeaveApplication
                    {
                        EmployeeId = formModel.EmployeeId,
                        EmployeeName = formModel.EmployeeName,
                        DepartmentId = (int?)(formModel.DepartmentId ?? profile.DepartmentId),
                        DepartmentName = !string.IsNullOrEmpty(formModel.DepartmentName) ? formModel.DepartmentName : "IT Software",
                        LeaveReason = formModel.LeaveReason,
                        FromDate = formModel.FromDate.Value.Date,
                        ToDate = formModel.ToDate.Value.Date,
                        TotalDays = formModel.TotalDays.Value,
                        Reason = formModel.Reason,
                        ContactDuringLeave = formModel.ContactDuringLeave,
                        Status = initialStatus,
                        CreatedOn = DateTime.Now,
                        UpdatedOn = DateTime.Now
                    };

                    DomainContext.LeaveApplications.Add(newApp);
                    DomainContext.SaveChanges();

                    // Record Level 0 submission audit in LeaveApprovals
                    var submitLog = new LeaveApproval
                    {
                        LeaveApplicationId = newApp.Id,
                        ApprovalLevel = 0,
                        ApproverId = profile.UserId,
                        ApproverName = profile.DisplayName,
                        Action = "Submitted",
                        Comments = "Leave application submitted by " + profile.DisplayName,
                        ActionDate = DateTime.Now,
                        CreatedAt = DateTime.Now
                    };
                    DomainContext.LeaveApprovals.Add(submitLog);
                    DomainContext.SaveChanges();

                    // Notify Head (or HOD if applicant has no reporting Head)
                    string submitTargetUserId = hasReportingHead
                        ? profile.HeadUserId
                        : (!string.IsNullOrEmpty(profile.HodUserId) ? profile.HodUserId : "HOD");
                    string submitAppNo = "LV-" + newApp.CreatedOn.Year + "-" + newApp.Id.ToString("D5");
                    SendLeaveNotification(
                        submitTargetUserId,
                        profile.DisplayName,
                        "New Leave Application (" + submitAppNo + ")",
                        $"{profile.DisplayName} applied for {newApp.LeaveReason} ({newApp.TotalDays:0} days)",
                        newApp.Id
                    );

                    TempData["SuccessMessage"] = "Leave application #" + newApp.Id + " submitted successfully (" + newApp.LeaveReason + ", " + newApp.TotalDays.ToString("0") + " days). You can now submit another application or view the submitted request in your history below.";
                    return RedirectToAction("LeaveApplications");
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("Apply leave error: " + ex);
                TempData["ErrorMessage"] = "Could not save leave application: " + ex.Message;

                formModel.ApprovalStatusList = BuildDraftStatusTimeline(profile);
                return View("LeaveApplications", new LeaveApplicationsPageViewModel
                {
                    Form = formModel,
                    Applications = new List<LeaveApplicationsViewModel>(),
                    IsHeadUser = profile.IsHead,
                    IsHodUser = profile.IsHod
                });
            }
        }

        // ============================================================
        // HEAD / HOD APPROVAL ACTIONS
        // ============================================================

        [HttpGet]
        [Route("LeaveApproval")]
        [Route("Approval")]
        public ActionResult LeaveApproval(string status = null, long? id = null)
        {
            var profile = GetCurrentUserProfile();
            var currentUser = IdentityContext.Users.FirstOrDefault(u => u.Id == profile.UserId || u.UserName == profile.UserName);
            bool isAdmin = IsUserAdmin(currentUser);

            // Subordinates where logged-in user is explicitly assigned as Head or HOD:
            var assignedSubordinateIds = IdentityContext.Users
                .Where(u => u.HeadUserId == profile.UserId || u.HodUserId == profile.UserId)
                .Select(u => u.Id)
                .ToList();

            IQueryable<LeaveApplication> query = DomainContext.LeaveApplications;

            if (isAdmin)
            {
                // Admin sees all applications
                if (!string.IsNullOrEmpty(status))
                {
                    query = query.Where(a => a.Status.Contains(status));
                }
            }
            else if (profile.IsHead || profile.IsHod)
            {
                if (assignedSubordinateIds.Any())
                {
                    // Approver sees applications belonging to their assigned subordinates that need review (excluding self leave)
                    query = query.Where(a =>
                        a.EmployeeId != profile.UserId &&
                        assignedSubordinateIds.Contains(a.EmployeeId) &&
                        ((profile.IsHead && (a.Status == "Pending Head Approval" || a.Status == "Pending")) ||
                         (profile.IsHod && (a.Status == "Pending HOD Approval" || a.Status == "Pending Head Approval" || a.Status == "Pending")) ||
                         (a.Status != null && a.Status.StartsWith("Reject"))));
                }
                else
                {
                    // Fallback when user is Head or HOD by role/designation, but explicit subordinate mapping is missing in DB
                    query = query.Where(a =>
                        a.EmployeeId != profile.UserId &&
                        ((profile.IsHead && (a.Status == "Pending Head Approval" || a.Status == "Pending")) ||
                         (profile.IsHod && (a.Status == "Pending HOD Approval" || a.Status == "Pending Head Approval" || a.Status == "Pending")) ||
                         (a.Status != null && a.Status.StartsWith("Reject"))));
                }

                if (!string.IsNullOrEmpty(status))
                {
                    query = query.Where(a => a.Status.Contains(status));
                }
            }
            else
            {
                // Regular employees see only their own applications in review filter if opened
                query = query.Where(a => a.EmployeeId == profile.UserId);
            }

            var appList = query
                .OrderByDescending(a => a.Id)
                .Take(50)
                .ToList()
                .Select(a =>
                {
                    var applicantProfile = GetUserProfileById(a.EmployeeId, a.EmployeeName);
                    var vm = MapToApprovalViewModel(a, applicantProfile);
                    vm.History = BuildApprovalStatusTimeline(a, applicantProfile);
                    return vm;
                })
                .ToList();

            // Only select if explicitly requested via id parameter
            LeaveApprovalViewModel selectedItem = null;
            if (id.HasValue && id.Value > 0)
            {
                selectedItem = appList.FirstOrDefault(a => a.LeaveApplicationId == id.Value);
                if (selectedItem == null)
                {
                    var singleApp = DomainContext.LeaveApplications.FirstOrDefault(a => a.Id == id.Value);
                    if (singleApp != null)
                    {
                        var applicantProfile = GetUserProfileById(singleApp.EmployeeId, singleApp.EmployeeName);
                        selectedItem = MapToApprovalViewModel(singleApp, applicantProfile);
                        selectedItem.History = BuildApprovalStatusTimeline(singleApp, applicantProfile);
                    }
                }
            }

            // Query employee leave applications for the overview grid (All Employees Leave Records)
            var allEmployeesHistory = new List<LeaveApprovalViewModel>();
            var today = DateTime.Today;

            var rawQuery = DomainContext.LeaveApplications.AsQueryable();
            if (!isAdmin)
            {
                if (assignedSubordinateIds.Any())
                {
                    // Head and HOD see subordinate leave records (excluding their own self leave, which belongs to My Leave History)
                    rawQuery = rawQuery.Where(a => a.EmployeeId != profile.UserId && assignedSubordinateIds.Contains(a.EmployeeId));
                }
                else if (profile.IsHead || profile.IsHod)
                {
                    // Head / HOD with no explicit assigned subordinate IDs see subordinates/other employee applications (excluding self)
                    rawQuery = rawQuery.Where(a => a.EmployeeId != profile.UserId);
                }
                else
                {
                    rawQuery = rawQuery.Where(a => a.EmployeeId == profile.UserId);
                }
            }

            var rawList = rawQuery
                .OrderByDescending(a => a.Id)
                .Take(500)
                .ToList();

            // Default sorting priority:
            // 1. Pending leave applications (Pending Head Approval, Pending HOD Approval, Pending)
            // 2. On leave today (Approved and FromDate <= Today <= ToDate)
            // 3. Approved leave applications
            // 4. Rejected / Other leave applications
            Func<LeaveApplication, int> getLeavePriority = a =>
            {
                string s = a.Status ?? "";
                if (s.StartsWith("Pending", StringComparison.OrdinalIgnoreCase) || s.Equals("Pending", StringComparison.OrdinalIgnoreCase))
                {
                    return 1; // 1. Pending first
                }
                if (s.Equals("Approved", StringComparison.OrdinalIgnoreCase) && a.FromDate.Date <= today && a.ToDate.Date >= today)
                {
                    return 2; // 2. On leave today
                }
                if (s.Equals("Approved", StringComparison.OrdinalIgnoreCase))
                {
                    return 3; // 3. Approved
                }
                return 4; // 4. Rejected / Others
            };

            allEmployeesHistory = rawList
                .OrderBy(a => getLeavePriority(a))
                .ThenByDescending(a => a.FromDate)
                .ThenByDescending(a => a.Id)
                .Select(a =>
                {
                    var applicantProfile = GetUserProfileById(a.EmployeeId, a.EmployeeName);
                    return MapToApprovalViewModel(a, applicantProfile);
                })
                .ToList();

            var pageModel = new LeaveApprovalPageViewModel
            {
                CurrentUserId = profile.UserId,
                CurrentUserName = profile.DisplayName,
                CurrentRole = profile.IsHod ? "HOD" : (profile.IsHead ? "Head" : "Employee"),
                CurrentApprovalLevel = profile.ApprovalLevel,
                SelectedStatus = status,
                Applications = appList,
                AllEmployeesLeaveHistory = allEmployeesHistory,
                SelectedApplication = selectedItem
            };

            return View("LeaveApproval", pageModel);
        }

        [HttpGet]
        [Route("Review/{id}")]
        public ActionResult Review(long id)
        {
            return RedirectToAction("LeaveApproval", new { id = id });
        }

        [HttpGet]
        [Route("LeaveQuickDetails/{id:long?}")]
        [Route("LeaveQuickDetails")]
        [Route("QuickDetails/{id:long?}")]
        [Route("QuickDetails")]
        public ActionResult LeaveQuickDetails(long? id)
        {
            try
            {
                if (!id.HasValue || id.Value <= 0)
                {
                    return Content("<div style='padding:40px 20px;text-align:center;color:#64748b;'><i class='fa fa-info-circle' style='font-size:32px;margin-bottom:10px;color:#94a3b8;'></i><div>Invalid leave application ID.</div></div>");
                }

                var profile = GetCurrentUserProfile();
                var app = DomainContext.LeaveApplications.FirstOrDefault(a => a.Id == id.Value);
                if (app == null)
                {
                    return Content("<div style='padding:40px 20px;text-align:center;color:#64748b;'><i class='fa fa-file-text-o' style='font-size:32px;margin-bottom:10px;color:#94a3b8;'></i><div style='font-size:15px;font-weight:700;'>Application Not Found</div><div style='font-size:13px;margin-top:4px;'>Leave application #" + id.Value + " was not found.</div></div>");
                }

                // Access check: Approvers (HOD or Head) OR the applicant themselves can view details
                bool isApplicant = string.Equals(app.EmployeeId, profile.UserId, StringComparison.OrdinalIgnoreCase) ||
                                   string.Equals(app.EmployeeName, profile.DisplayName, StringComparison.OrdinalIgnoreCase) ||
                                   string.Equals(app.EmployeeName, profile.UserName, StringComparison.OrdinalIgnoreCase);

                if (!profile.IsHead && !profile.IsHod && !isApplicant)
                {
                    return new HttpUnauthorizedResult("You are not authorized to view this leave application.");
                }

                var applicantProfile = GetUserProfileById(app.EmployeeId, app.EmployeeName);
                var vm = MapToApprovalViewModel(app, applicantProfile);
                try
                {
                    vm.History = BuildApprovalStatusTimeline(app, applicantProfile);
                }
                catch (Exception timelineEx)
                {
                    System.Diagnostics.Trace.TraceError("BuildApprovalStatusTimeline error: " + timelineEx);
                    vm.History = new List<LeaveApprovalStatusItem>();
                }

                bool isAdmin = string.Equals(profile.UserName, "admin", StringComparison.OrdinalIgnoreCase) ||
                               User.IsInRole("Administrator");

                bool isAssignedHead = !string.IsNullOrEmpty(applicantProfile.HeadUserId) &&
                                      string.Equals(applicantProfile.HeadUserId, profile.UserId, StringComparison.OrdinalIgnoreCase);
                bool isAssignedHod = !string.IsNullOrEmpty(applicantProfile.HodUserId) &&
                                     string.Equals(applicantProfile.HodUserId, profile.UserId, StringComparison.OrdinalIgnoreCase);

                // If user is Admin, they have both Head & HOD authority if not explicitly assigned
                if (isAdmin)
                {
                    isAssignedHead = true;
                    isAssignedHod = true;
                }

                bool isRejectedApp = app.Status != null && app.Status.StartsWith("Reject", StringComparison.OrdinalIgnoreCase);
                bool isPendingHead = app.Status == "Pending Head Approval" || app.Status == "Pending";
                bool isPendingHod = app.Status == "Pending HOD Approval";

                // HOD can act on: Pending HOD Approval, OR Pending Head Approval (Bypass Head directly), OR Rejected apps
                bool isUserHod = isAssignedHod || profile.IsHod || isAdmin;
                bool isUserHead = isAssignedHead || profile.IsHead || isAdmin;

                bool canActAsHead = isUserHead && (isPendingHead || isRejectedApp);
                bool canActAsHod = isUserHod && (isPendingHod || isPendingHead || isRejectedApp);

                // If user is HOD (or Admin), they act as HOD with authority to approve/reject directly
                bool actingAsHod = false;
                if (profile.IsHod || isAdmin)
                {
                    actingAsHod = true;
                }
                else if (canActAsHod && !canActAsHead)
                {
                    actingAsHod = true;
                }
                else if (canActAsHod && canActAsHead)
                {
                    actingAsHod = isPendingHod;
                }

                bool canTakeAction = (canActAsHead && isAssignedHead) || (canActAsHod && (isAssignedHod || profile.IsHod)) || isAdmin;

                var otherAppsRaw = DomainContext.LeaveApplications
                    .Where(a => a.Id != app.Id &&
                           (a.EmployeeId == app.EmployeeId || a.EmployeeName == app.EmployeeName) &&
                           (a.Status == "Approved" || a.Status.StartsWith("Pending") || a.Status == "Pending"))
                    .Select(a => new
                    {
                        Id = a.Id,
                        Status = a.Status,
                        FromDate = a.FromDate,
                        ToDate = a.ToDate
                    })
                    .ToList();

                var otherApps = otherAppsRaw.Select(a =>
                {
                    dynamic expando = new System.Dynamic.ExpandoObject();
                    var dict = (System.Collections.Generic.IDictionary<string, object>)expando;
                    dict["Id"] = a.Id;
                    dict["Status"] = a.Status;
                    dict["FromDate"] = a.FromDate;
                    dict["ToDate"] = a.ToDate;
                    return expando;
                }).ToList<dynamic>();

                ViewBag.IsHod = actingAsHod;
                ViewBag.IsHead = !actingAsHod;
                ViewBag.IsApproverRole = isAssignedHead || isAssignedHod || isAdmin || profile.IsHead || profile.IsHod;
                ViewBag.IsApplicant = isApplicant;
                ViewBag.CurrentRole = actingAsHod ? "HOD" : (canActAsHead ? "Head" : (profile.IsHod ? "HOD" : (profile.IsHead ? "Head" : "Applicant")));
                ViewBag.CanTakeAction = canTakeAction;
                ViewBag.EmployeeOtherApps = otherApps;

                return PartialView("_LeaveQuickDrawer", vm);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("LeaveQuickDetails error: " + ex);
                return Content("<div style='padding:25px;margin:20px;background:#fef2f2;border:1px solid #fecaca;border-radius:8px;color:#991b1b;'>" +
                               "<h4 style='margin-top:0;font-weight:700;font-size:15px;'><i class='fa fa-exclamation-triangle'></i> Error Loading Details</h4>" +
                               "<p style='font-size:13px;'>" + Server.HtmlEncode(ex.Message) + "</p>" +
                               "<pre style='font-size:11px;max-height:250px;overflow:auto;background:#ffffff;padding:10px;border-radius:4px;border:1px solid #fee2e2;color:#b91c1c;'>" + Server.HtmlEncode(ex.ToString()) + "</pre>" +
                               "</div>");
            }
        }

        [HttpPost]
        [Route("ProcessApproval")]
        [ValidateAntiForgeryToken]
        public ActionResult ProcessApproval(LeaveApprovalActionViewModel model)
        {
            var profile = GetCurrentUserProfile();
            if (!profile.IsHead && !profile.IsHod)
            {
                return new HttpUnauthorizedResult("Only Head or HOD users can take approval actions.");
            }

            if (model == null || model.LeaveApplicationId <= 0)
            {
                TempData["ErrorMessage"] = "Invalid leave application.";
                return RedirectToAction("LeaveApproval");
            }

            string action = (model.Action ?? "").Trim();
            bool isApprove = string.Equals(action, "Approve", StringComparison.OrdinalIgnoreCase) ||
                             string.Equals(action, "Approved", StringComparison.OrdinalIgnoreCase);
            bool isReject = string.Equals(action, "Reject", StringComparison.OrdinalIgnoreCase) ||
                            string.Equals(action, "Rejected", StringComparison.OrdinalIgnoreCase);
            bool isUpdateApproved = string.Equals(action, "UpdateApproved", StringComparison.OrdinalIgnoreCase);

            if (!isApprove && !isReject && !isUpdateApproved)
            {
                TempData["ErrorMessage"] = "Invalid action specified.";
                return RedirectToAction("LeaveApproval", new { id = model.LeaveApplicationId });
            }

            if (isReject && string.IsNullOrWhiteSpace(model.Comments))
            {
                TempData["ErrorMessage"] = "Comments are required when rejecting a leave request.";
                return RedirectToAction("LeaveApproval", new { id = model.LeaveApplicationId });
            }

            var app = DomainContext.LeaveApplications.FirstOrDefault(a => a.Id == model.LeaveApplicationId);
            if (app == null)
            {
                TempData["ErrorMessage"] = "Leave application not found.";
                return RedirectToAction("LeaveApproval");
            }

            // If Head or HOD edited FromDate and ToDate during review or post-approval update, validate and update them
            bool isAppPendingOrRejected = app.Status != null &&
                (app.Status.StartsWith("Pending", StringComparison.OrdinalIgnoreCase) ||
                 app.Status.StartsWith("Reject", StringComparison.OrdinalIgnoreCase));
            bool isAppApproved = string.Equals(app.Status, "Approved", StringComparison.OrdinalIgnoreCase);
            if ((profile.IsHead || profile.IsHod) && (isAppPendingOrRejected || (isUpdateApproved && isAppApproved)) && model.FromDate.HasValue && model.ToDate.HasValue)
            {
                var fromDate = model.FromDate.Value.Date;
                var toDate = model.ToDate.Value.Date;

                if (isApprove || isUpdateApproved)
                {
                    // 1. Order Check: ToDate cannot be earlier than FromDate
                    if (toDate < fromDate)
                    {
                        TempData["ErrorMessage"] = "To date cannot be earlier than From date.";
                        return RedirectToAction("LeaveApproval", new { id = model.LeaveApplicationId });
                    }

                    // 2. Max 10 days Check:
                    if ((toDate - fromDate).TotalDays + 1 > 10)
                    {
                        TempData["ErrorMessage"] = "Leave Period cannot exceed 10 days. Please select up to 10 days only.";
                        return RedirectToAction("LeaveApproval", new { id = model.LeaveApplicationId });
                    }

                    // 4. Duplicate / Overlapping Date Check:
                    bool hasOverlappingDate = DomainContext.LeaveApplications.Any(a =>
                        a.Id != app.Id &&
                        (a.EmployeeId == app.EmployeeId || a.EmployeeName == app.EmployeeName) &&
                        (a.Status == "Approved" || a.Status.StartsWith("Pending") || a.Status == "Pending") &&
                        a.FromDate <= toDate && a.ToDate >= fromDate);

                    if (hasOverlappingDate)
                    {
                        TempData["ErrorMessage"] = "You already have a leave application for the selected date(s).";
                        return RedirectToAction("LeaveApproval", new { id = model.LeaveApplicationId });
                    }
                }

                app.FromDate = fromDate;
                app.ToDate = toDate;
                if (model.TotalDays.HasValue && model.TotalDays.Value > 0)
                {
                    app.TotalDays = model.TotalDays.Value;
                }
                else
                {
                    app.TotalDays = (decimal)(toDate - fromDate).TotalDays + 1;
                }
            }

            if (isUpdateApproved)
            {
                if (!isAppApproved)
                {
                    TempData["ErrorMessage"] = "Only approved leave applications can be updated with this action.";
                    return RedirectToAction("LeaveApproval", new { id = model.LeaveApplicationId });
                }

                DomainContext.LeaveApprovals.Add(new LeaveApproval
                {
                    LeaveApplicationId = app.Id,
                    ApprovalLevel = profile.IsHod ? 2 : 1,
                    ApproverId = profile.UserId,
                    ApproverName = profile.DisplayName,
                    Action = "Updated",
                    Comments = string.IsNullOrWhiteSpace(model.Comments) ? "Leave details updated." : model.Comments.Trim(),
                    ActionDate = DateTime.Now,
                    CreatedAt = DateTime.Now
                });

                DomainContext.SaveChanges();
                TempData["SuccessMessage"] = "Leave details and comments updated successfully.";
                return RedirectToAction("LeaveApproval", new { id = model.LeaveApplicationId });
            }

            var applicantProfile = GetUserProfileById(app.EmployeeId, app.EmployeeName);
            bool isAdmin = string.Equals(profile.UserName, "admin", StringComparison.OrdinalIgnoreCase) ||
                           User.IsInRole("Administrator");

            bool isAssignedHead = !string.IsNullOrEmpty(applicantProfile.HeadUserId) &&
                                  string.Equals(applicantProfile.HeadUserId, profile.UserId, StringComparison.OrdinalIgnoreCase);
            bool isAssignedHod = !string.IsNullOrEmpty(applicantProfile.HodUserId) &&
                                 string.Equals(applicantProfile.HodUserId, profile.UserId, StringComparison.OrdinalIgnoreCase);

            if (isAdmin)
            {
                isAssignedHead = true;
                isAssignedHod = true;
            }

            // Determine whether action is being taken at Head level (Stage 1) or HOD level (Stage 2):
            bool isPendingHead = app.Status == "Pending Head Approval" || app.Status == "Pending";
            bool isPendingHod = app.Status == "Pending HOD Approval";

            // If user is HOD (or Admin), they act with HOD authority to directly approve/reject, bypassing Head if needed
            bool actingAsHod = false;
            bool wasHeadBypassed = false;

            if (profile.IsHod || isAdmin)
            {
                actingAsHod = true;
                if (isPendingHead)
                {
                    wasHeadBypassed = true;
                }
            }
            else if (isPendingHod)
            {
                actingAsHod = true;
            }
            else if (isPendingHead)
            {
                actingAsHod = false;
            }
            else
            {
                // In case of rejected re-approval
                actingAsHod = isAssignedHod && !isAssignedHead;
            }

            // Execute State Transition:
            string newStatus = app.Status;
            int approvalLevel = actingAsHod ? 2 : 1;

            if (actingAsHod)
            {
                if (isApprove)
                {
                    newStatus = "Approved";
                }
                else
                {
                    newStatus = "Rejected by HOD";
                }
            }
            else // Acting as Head
            {
                if (isApprove)
                {
                    newStatus = "Pending HOD Approval";
                }
                else
                {
                    newStatus = "Rejected by Head";
                }
            }

            app.Status = newStatus;
            app.UpdatedOn = DateTime.Now;

            if (actingAsHod && wasHeadBypassed && !string.IsNullOrEmpty(applicantProfile.HeadUserId))
            {
                // When HOD directly approves or rejects, Head level action reflects HOD's direct decision (e.g. Approved)
                var bypassRecord = new LeaveApproval
                {
                    LeaveApplicationId = app.Id,
                    ApprovalLevel = 1,
                    ApproverId = applicantProfile.HeadUserId,
                    ApproverName = !string.IsNullOrEmpty(applicantProfile.HeadName) ? applicantProfile.HeadName : "Head",
                    Action = isApprove ? "Approved" : "Rejected",
                    Comments = isApprove ? "Directly approved by HOD." : "Directly rejected by HOD.",
                    ActionDate = DateTime.Now,
                    CreatedAt = DateTime.Now
                };
                DomainContext.LeaveApprovals.Add(bypassRecord);
            }

            var approvalRecord = new LeaveApproval
            {
                LeaveApplicationId = app.Id,
                ApprovalLevel = approvalLevel,
                ApproverId = profile.UserId,
                ApproverName = profile.DisplayName,
                Action = isApprove ? "Approved" : "Rejected",
                Comments = !string.IsNullOrWhiteSpace(model.Comments) ? model.Comments.Trim() : (isApprove ? "Approved" : "Rejected"),
                ActionDate = DateTime.Now,
                CreatedAt = DateTime.Now
            };

            DomainContext.LeaveApprovals.Add(approvalRecord);
            DomainContext.SaveChanges();

            // Dispatch Notifications based on approval workflow stage
            try
            {
                string appNo = "LV-" + app.CreatedOn.Year + "-" + app.Id.ToString("D5");
                if (actingAsHod)
                {
                    // Stage 3: HOD Decision -> Push notification to Applicant
                    string hodTitle = isApprove
                        ? (wasHeadBypassed ? "Leave Application Approved by HOD (Direct)" : "Leave Application Approved by HOD")
                        : "Leave Application Rejected by HOD";
                    string hodMsg = isApprove
                        ? $"Your leave application for {app.LeaveReason} ({app.TotalDays:0} days) has been APPROVED by HOD {profile.DisplayName}."
                        : $"Your leave application for {app.LeaveReason} ({app.TotalDays:0} days) was REJECTED by HOD {profile.DisplayName}. Reason: {approvalRecord.Comments}";

                    SendLeaveNotification(app.EmployeeId, profile.DisplayName, hodTitle, hodMsg, app.Id);
                }
                else // Head
                {
                    if (isApprove)
                    {
                        // Stage 2: Head Approved -> Notify Applicant & Notify HOD
                        string appNotifyTitle = "Leave Approved by Head";
                        string appNotifyMsg = $"Your leave request for {app.LeaveReason} ({app.TotalDays:0} days) was approved by Head {profile.DisplayName} and forwarded to HOD for final approval.";
                        SendLeaveNotification(app.EmployeeId, profile.DisplayName, appNotifyTitle, appNotifyMsg, app.Id);

                        // Resolve HOD user id to notify
                        string hodUserId = !string.IsNullOrEmpty(applicantProfile.HodUserId) ? applicantProfile.HodUserId : profile.HodUserId;
                        string hodNotifyTitle = "Leave Pending HOD Approval";
                        string hodNotifyMsg = $"Head {profile.DisplayName} approved {app.EmployeeName}'s leave application ({app.LeaveReason}, {app.TotalDays:0} days). Pending your review.";
                        SendLeaveNotification(hodUserId, profile.DisplayName, hodNotifyTitle, hodNotifyMsg, app.Id);
                    }
                    else
                    {
                        // Head Rejected -> Notify Applicant
                        string appRejectTitle = "Leave Application Rejected";
                        string appRejectMsg = $"Your leave application for {app.LeaveReason} ({app.TotalDays:0} days) was REJECTED by Head {profile.DisplayName}. Reason: {approvalRecord.Comments}";
                        SendLeaveNotification(app.EmployeeId, profile.DisplayName, appRejectTitle, appRejectMsg, app.Id);
                    }
                }
            }
            catch (Exception notiEx)
            {
                System.Diagnostics.Trace.TraceError("ProcessApproval notification dispatch error: " + notiEx);
            }

            TempData["SuccessMessage"] = isApprove
                ? $"Application #{app.Id} approved successfully. New status: {newStatus}"
                : $"Application #{app.Id} rejected. Reason: {model.Comments}";
            return RedirectToAction("LeaveApproval");
        }

        // ============================================================
        // MAPPERS
        // ============================================================

        private LeaveApplicationsViewModel MapToViewModel(LeaveApplication a, UserHierarchyProfile profile)
        {
            return new LeaveApplicationsViewModel
            {
                Id = a.Id,
                ApplicationNo = "LV-" + a.CreatedOn.Year + "-" + a.Id.ToString("D5"),
                EmployeeId = a.EmployeeId,
                EmployeeName = a.EmployeeName,
                DepartmentId = a.DepartmentId,
                DepartmentName = !string.IsNullOrEmpty(a.DepartmentName) ? a.DepartmentName : profile.DepartmentName,
                Designation = profile.Designation,
                ReportingHeadName = profile.HeadName,
                HodName = profile.HodName,
                LeaveReason = a.LeaveReason,
                FromDate = a.FromDate,
                ToDate = a.ToDate,
                TotalDays = a.TotalDays,
                Reason = a.Reason,
                ContactDuringLeave = a.ContactDuringLeave,
                Status = a.Status,
                CreatedOn = a.CreatedOn,
                UpdatedOn = a.UpdatedOn
            };
        }

        private LeaveApprovalViewModel MapToApprovalViewModel(LeaveApplication a, UserHierarchyProfile profile)
        {
            return new LeaveApprovalViewModel
            {
                Id = a.Id,
                LeaveApplicationId = a.Id,
                ApplicationNo = "LV-" + a.CreatedOn.Year + "-" + a.Id.ToString("D5"),
                EmployeeId = a.EmployeeId,
                EmployeeName = a.EmployeeName,
                DepartmentId = a.DepartmentId,
                DepartmentName = !string.IsNullOrEmpty(a.DepartmentName) ? a.DepartmentName : profile.DepartmentName,
                Designation = profile.Designation,
                ReportingHeadName = profile.HeadName,
                HodName = profile.HodName,
                LeaveReason = a.LeaveReason,
                FromDate = a.FromDate,
                ToDate = a.ToDate,
                TotalDays = a.TotalDays,
                Reason = a.Reason,
                ContactDuringLeave = a.ContactDuringLeave,
                ApplicationStatus = a.Status,
                CreatedAt = a.CreatedOn
            };
        }
    }
}