// TicketDesk - Attribution notice
// Contributor(s):
//
//      Stephen Redd (https://github.com/stephenredd)
//
// This file is distributed under the terms of the Microsoft Public
// License (Ms-PL). See http://opensource.org/licenses/MS-PL
// for the complete terms of use.
//
// For any distribution that contains code from this file, this notice of
// attribution must remain intact, and a copy of the license must be
// provided to the recipient.

using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.Entity;
using System.Globalization;
using System.Linq;
using System.Security;
using System.Text;
using System.Threading.Tasks;
using System.Web.Mvc;
using TicketDesk.Domain;
using TicketDesk.Domain.Model;
using TicketDesk.Web.Identity;
using TicketDesk.Web.Identity.Model;
using TicketDesk.IO;
using TicketDesk.Localization.Controllers;
using TicketDesk.Web.Client.Infrastructure.Filters;
using TicketDesk.Web.Client.Infrastructure.Helpers;
using Microsoft.AspNet.Identity;

using TicketDesk.Web.Identity;

using System.Data;
using System.Data.SqlClient;
using log4net;

namespace TicketDesk.Web.Client.Controllers
{
    [RoutePrefix("ticket-activity")]
    [Route("{action}")]
    //[TdAuthorize(Roles = "TdInternalUsers,TdHelpDeskUsers,TdAdministrators,TdDeveloper")]
    [ValidateInput(false)]
    [VgAuthorization]
    public class TicketActivityController : Controller
    {
        private TdDomainContext Context { get; set; }
        private TicketDeskUserManager UserManager { get; set; }

        public TicketActivityController(TdDomainContext context, TicketDeskUserManager userManager)
        {
            Context = context;
            UserManager = userManager;
        }

        [AllowAnonymous]
        [HttpGet]
        [Route("get-disabled-holidays")]
        public async Task<JsonResult> GetDisabledHolidays()
        {
            var holidays = await Context.Mst_Holidays
                .Where(h => h.IsActive)
                .ToListAsync();

            var formattedDates = new List<string>();
            foreach (var h in holidays)
            {
                int daySpan = Math.Max(1, (int)Math.Ceiling(h.Days));
                for (int i = 0; i < daySpan; i++)
                {
                    var dateStr = h.HolidayDate.Date.AddDays(i).ToString("dd/MM/yyyy");
                    if (!formattedDates.Contains(dateStr))
                    {
                        formattedDates.Add(dateStr);
                    }
                }
            }

            var userSatPolicies = new Dictionary<string, int>();
            try
            {
                var userSettings = await Context.Set<UserSetting>().ToListAsync();
                List<TicketDeskUser> users = new List<TicketDeskUser>();
                if (UserManager != null && UserManager.Users != null)
                {
                    users = await UserManager.Users.ToListAsync();
                }
                if (users == null || users.Count == 0)
                {
                    using (var idCtx = new TdIdentityContext())
                    {
                        users = await idCtx.Users.ToListAsync();
                    }
                }

                foreach (var s in userSettings)
                {
                    if (!string.IsNullOrWhiteSpace(s.UserId))
                    {
                        int mode = s.SatOffMode.HasValue ? (int)s.SatOffMode.Value : 2;
                        var uid = s.UserId.ToLower().Trim();
                        userSatPolicies[uid] = mode;

                        var matchUser = users.FirstOrDefault(u => u.Id.Equals(s.UserId, StringComparison.OrdinalIgnoreCase));
                        if (matchUser != null)
                        {
                            if (!string.IsNullOrWhiteSpace(matchUser.UserName))
                                userSatPolicies[matchUser.UserName.ToLower().Trim()] = mode;
                            if (!string.IsNullOrWhiteSpace(matchUser.DisplayName))
                                userSatPolicies[matchUser.DisplayName.ToLower().Trim()] = mode;
                            if (!string.IsNullOrWhiteSpace(matchUser.Email))
                                userSatPolicies[matchUser.Email.ToLower().Trim()] = mode;
                        }
                    }
                }
            }
            catch { }

            var userLeaves = new Dictionary<string, List<string>>();
            try
            {
                var approvedLeaves = await Context.LeaveApplications
                    .Where(l => l.Status == "Approved")
                    .ToListAsync();

                List<TicketDeskUser> allUsers = new List<TicketDeskUser>();
                if (UserManager != null && UserManager.Users != null)
                {
                    allUsers = await UserManager.Users.ToListAsync();
                }
                if (allUsers == null || allUsers.Count == 0)
                {
                    using (var idCtx = new TdIdentityContext())
                    {
                        allUsers = await idCtx.Users.ToListAsync();
                    }
                }

                foreach (var leave in approvedLeaves)
                {
                    var leaveDates = new List<string>();
                    for (var d = leave.FromDate.Date; d <= leave.ToDate.Date; d = d.AddDays(1))
                    {
                        leaveDates.Add(d.ToString("dd/MM/yyyy"));
                    }

                    if (!string.IsNullOrWhiteSpace(leave.EmployeeId))
                    {
                        var empIdKey = leave.EmployeeId.ToLower().Trim();
                        if (!userLeaves.ContainsKey(empIdKey)) userLeaves[empIdKey] = new List<string>();
                        userLeaves[empIdKey].AddRange(leaveDates);
                    }

                    if (!string.IsNullOrWhiteSpace(leave.EmployeeName))
                    {
                        var empNameKey = leave.EmployeeName.ToLower().Trim();
                        if (!userLeaves.ContainsKey(empNameKey)) userLeaves[empNameKey] = new List<string>();
                        userLeaves[empNameKey].AddRange(leaveDates);
                    }

                    var matchedUser = allUsers.FirstOrDefault(u => 
                        u.Id.Equals(leave.EmployeeId, StringComparison.OrdinalIgnoreCase) ||
                        (!string.IsNullOrEmpty(u.DisplayName) && u.DisplayName.Equals(leave.EmployeeName, StringComparison.OrdinalIgnoreCase)) ||
                        (!string.IsNullOrEmpty(u.UserName) && u.UserName.Equals(leave.EmployeeName, StringComparison.OrdinalIgnoreCase)));

                    if (matchedUser != null)
                    {
                        var keysToMap = new[] { matchedUser.Id, matchedUser.UserName, matchedUser.DisplayName, matchedUser.Email };
                        foreach (var key in keysToMap)
                        {
                            if (!string.IsNullOrWhiteSpace(key))
                            {
                                var k = key.ToLower().Trim();
                                if (!userLeaves.ContainsKey(k)) userLeaves[k] = new List<string>();
                                userLeaves[k].AddRange(leaveDates);
                            }
                        }
                    }
                }

                // Distinctify date lists
                foreach (var k in userLeaves.Keys.ToList())
                {
                    userLeaves[k] = userLeaves[k].Distinct().ToList();
                }
            }
            catch { }

            return Json(new { holidays = formattedDates, userSatPolicies = userSatPolicies, userLeaves = userLeaves }, JsonRequestBehavior.AllowGet);
        }

        [Route("load-activity")]
        public async Task<ActionResult> LoadActivity(TicketActivity activity, int ticketId, Guid? tempId)
        {
            var ticket = await Context.Tickets.FindAsync(ticketId);
            Context.TicketActions.IsTicketActivityValid(ticket, activity);
            ViewBag.CommentRequired = activity.IsCommentRequired();
            ViewBag.Activity = activity;
            ViewBag.TempId = tempId ?? Guid.NewGuid();
            ViewBag.IsEditorDefaultHtml = Context.TicketDeskSettings.ClientSettings.GetDefaultTextEditorType() == "summernote";
            var moduleList = Context.MstModules
                .Where(m => m.ProjectID == ticket.ProjectId)
                .Select(n => new { Value = n.ID, Text = n.Name })
                .ToList();

            ViewBag.ModuleSelectList = new SelectList(moduleList, "Value", "Text", ticket.ModuleID);
            if (activity == TicketActivity.EditTicketInfo)
            {
                await SetProjectInfoForModelAsync(ticket);
            }
            else if (activity == TicketActivity.SubTicket)
            {
                ticket.Details = string.Empty;
            }
            else if (activity == TicketActivity.SubTicket)
            {
                ticket.Details = string.Empty;
                return PartialView("_SubTicket", ticket);
            }
            else if (activity == TicketActivity.ApproveTask)
            {
                return PartialView("_ApproveTask", ticket);
            }
            else if (activity == TicketActivity.Live)
            {
                ticket.IsLive = true;
            }
            return PartialView("_ActivityForm", ticket);
        }

        //TODO: Added By Vishnu 28-07-2026 to 11-12-2026
        [HttpPost]
        [Route("GetApprovedTask")]
        public async Task<ActionResult> GetApprovedTask(int ticketId)
        {
            var ticket = await Context.Tickets.FindAsync(ticketId);

            if (ticket == null)
                return Json(new { success = false, message = "Ticket not found" });

            var currentUserId = User.Identity.GetUserId();
            ticket.ApprovedTask = true;
            ticket.ApprovedDateTime = DateTimeOffset.Now;
            var ticketEvent = TicketEvent.CreateActivityEvent(currentUserId, TicketActivity.ApproveTask, null, null, null);
            ticketEvent.Status = "Approved";
            ticket.TicketEvents.Add(ticketEvent);

            await Context.SaveChangesAsync();

            return Json(new { success = true });
        }

        private async Task SetProjectInfoForModelAsync(Ticket ticket)
        {
            var projectCount = await Context.Projects.CountAsync();
            var isMulti = (projectCount > 1);
            ViewBag.IsMultiProject = isMulti;
        }

        [Route("activity-buttons")]
        public ActionResult ActivityButtons(int ticketId)
        {
            //WARNING! This is also used as a child action and cannot be made async in MVC 5
            var ticket = Context.Tickets.Find(ticketId);
            var activities = Context.TicketActions.GetValidTicketActivities(ticket);
            ViewBag.ApprovedTask = ticket != null ? ticket.ApprovedTask : false;
            ViewBag.TicketId = ticketId;
            ViewBag.Ticket = ticket;
            return PartialView("_ActivityButtons", activities);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Route("add-comment")]
        public async Task<ActionResult> AddComment(int ticketId, [ModelBinder(typeof(SummernoteModelBinder))] string comment, Guid? tempId)
        {
            if (tempId.HasValue && !string.IsNullOrEmpty(comment))
            {
                // Normal attachments
                var pendingPath = $"/file/pending/{tempId.Value}/";
                var permPath = $"/file/{ticketId}/";
                comment = System.Text.RegularExpressions.Regex.Replace(comment, System.Text.RegularExpressions.Regex.Escape(pendingPath), permPath, System.Text.RegularExpressions.RegexOptions.IgnoreCase);

                // Media attachments
                var mediaPendingPath = $"/file/media/pending/{tempId.Value}/";
                var mediaPermPath = $"/file/media/{ticketId}/";
                comment = System.Text.RegularExpressions.Regex.Replace(comment, System.Text.RegularExpressions.Regex.Escape(mediaPendingPath), mediaPermPath, System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            }

            var activityFn = Context.TicketActions.AddComment(comment);
            var result = await PerformTicketAction(ticketId, activityFn, TicketActivity.AddComment);

            if (result is EmptyResult && tempId.HasValue)
            {
                var pendingFiles = TicketDesk.IO.TicketDeskFileStore.ListAttachmentInfo(tempId.Value.ToString(), true).ToList();
                foreach (var file in pendingFiles)
                {
                    TicketDesk.IO.TicketDeskFileStore.MoveFile(file.Name, tempId.Value.ToString(), ticketId.ToString(), true, false);
                }

                var mediaFiles = TicketDesk.IO.TicketDeskFileStore.ListAttachmentInfo(tempId.Value.ToString(), true, "ticketdesk-mediaAttachments").ToList();
                foreach (var file in mediaFiles)
                {
                    TicketDesk.IO.TicketDeskFileStore.MoveFile(file.Name, tempId.Value.ToString(), ticketId.ToString(), true, false, "ticketdesk-mediaAttachments");
                }
            }

            return result;
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Route("assign")]
        public async Task<ActionResult> Assign(int ticketId, [ModelBinder(typeof(SummernoteModelBinder))] string comment, string assignedTo, string priority, string dueDateAsString)
        {
            await ValidateDueDateForAssignmentAsync(ticketId, assignedTo, dueDateAsString);
            var activityFn = Context.TicketActions.Assign(comment, assignedTo, priority, dueDateAsString);
            return await PerformTicketAction(ticketId, activityFn, TicketActivity.Assign);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Route("cancel-more-info")]
        public async Task<ActionResult> CancelMoreInfo(int ticketId, [ModelBinder(typeof(SummernoteModelBinder))] string comment)
        {
            var activityFn = Context.TicketActions.CancelMoreInfo(comment);
            return await PerformTicketAction(ticketId, activityFn, TicketActivity.CancelMoreInfo);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Route("close")]
        public async Task<ActionResult> Close(int ticketId, [ModelBinder(typeof(SummernoteModelBinder))] string comment)
        {
            var activityFn = Context.TicketActions.Close(comment);
            return await PerformTicketAction(ticketId, activityFn, TicketActivity.Close);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Route("edit-ticket-info")]
        public async Task<ActionResult> EditTicketInfo(
            int ticketId,
            int projectId,
            [ModelBinder(typeof(SummernoteModelBinder))] string comment,
            string title,
            string details,
            string priority,
            string dueDateAsString,
            string ticketType,
            string category,
            string owner,
            string tagList,
            decimal? estimatedDuration,
            decimal? actualDuration,
            string targetDateAsString,
            string resolutionDateAsString,
            string receivedDateAsString,
            string requiredBy,
            int? moduleID = null)
        {
            details = details.StripHtmlWhenEmpty();
            receivedDateAsString = receivedDateAsString ?? Request.Form["ReceivedDateAsString"];
            requiredBy = requiredBy ?? Request.Form["RequiredBy"];
            if (!moduleID.HasValue && !string.IsNullOrEmpty(Request.Form["ModuleID"]))
            {
                var rawMid = Request.Form["ModuleID"];
                if (rawMid.Contains("|")) rawMid = rawMid.Split('|')[0];
                int mid;
                if (int.TryParse(rawMid, out mid))
                {
                    moduleID = mid;
                }
            }
            owner = string.IsNullOrWhiteSpace(owner) ? Request.Form["Owner"] : owner;
            if (string.IsNullOrWhiteSpace(owner))
            {
                var existingTicket = await Context.Tickets.FindAsync(ticketId);
                if (existingTicket != null)
                {
                    owner = existingTicket.Owner;
                }
            }
            var projectName = await Context.Projects.Where(p => p.ProjectId == projectId).Select(s => s.ProjectName).FirstOrDefaultAsync();
            var activityFn = Context.TicketActions.EditTicketInfo(comment, projectId, projectName, title, details, priority, dueDateAsString, ticketType, category, owner, tagList, estimatedDuration, actualDuration, targetDateAsString, resolutionDateAsString, receivedDateAsString, requiredBy, moduleID, Context.TicketDeskSettings);
            return await PerformTicketAction(ticketId, activityFn, TicketActivity.EditTicketInfo);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Route("force-close")]
        public async Task<ActionResult> ForceClose(int ticketId, [ModelBinder(typeof(SummernoteModelBinder))] string comment)
        {
            var activityFn = Context.TicketActions.ForceClose(comment);
            return await PerformTicketAction(ticketId, activityFn, TicketActivity.ForceClose);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Route("live")]
        public async Task<ActionResult> Live(int ticketId, bool isLive, [ModelBinder(typeof(SummernoteModelBinder))] string comment)
        {
            //var activityFn = Context.TicketActions.Live(comment);
            var activityFn = Context.TicketActions.Live(comment, isLive);
            return await PerformTicketAction(
                ticketId,
                activityFn,
                TicketActivity.Live
            );
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Route("give-up")]
        public async Task<ActionResult> GiveUp(int ticketId, [ModelBinder(typeof(SummernoteModelBinder))] string comment)
        {
            var activityFn = Context.TicketActions.GiveUp(comment);
            return await PerformTicketAction(ticketId, activityFn, TicketActivity.GiveUp);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Route("hold")]
        public async Task<ActionResult> Hold(int ticketId, [ModelBinder(typeof(SummernoteModelBinder))] string comment)
        {
            var clean = System.Text.RegularExpressions.Regex.Replace(comment ?? "", "<.*?>", "").Replace("&nbsp;", "").Trim();
            if (string.IsNullOrWhiteSpace(clean))
            {
                ModelState.AddModelError("Comment", "Remark / Comment is required to hold the ticket.");
            }
            var activityFn = Context.TicketActions.Hold(comment);
            return await PerformTicketAction(ticketId, activityFn, TicketActivity.Hold);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Route("unhold")]
        public async Task<ActionResult> UnHold(int ticketId, [ModelBinder(typeof(SummernoteModelBinder))] string comment)
        {
            var clean = System.Text.RegularExpressions.Regex.Replace(comment ?? "", "<.*?>", "").Replace("&nbsp;", "").Trim();
            if (string.IsNullOrWhiteSpace(clean))
            {
                ModelState.AddModelError("Comment", "Remark / Comment is required to unhold the ticket.");
            }
            var activityFn = Context.TicketActions.UnHold(comment);
            return await PerformTicketAction(ticketId, activityFn, TicketActivity.UnHold);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Route("modify-attachments")]
        public async Task<ActionResult> ModifyAttachments(int ticketId, [ModelBinder(typeof(SummernoteModelBinder))] string comment, Guid tempId, string deleteFiles)
        {
            var demoMode = (ConfigurationManager.AppSettings["ticketdesk:DemoModeEnabled"] ?? "false").Equals("true", StringComparison.InvariantCultureIgnoreCase);
            if (demoMode)
            {
                return new EmptyResult();
            }
            //most of this action is performed directly against the storage provider, outside the business domain's control.
            //  All the business domain has to do is record the activity log and comments
            Action<Ticket> activityFn = ticket =>
           {
               //TODO: it might make sense to move the string building part of this over to the TicketDeskFileStore too?
               var sb = new StringBuilder(comment);
               if (!string.IsNullOrEmpty(deleteFiles))
               {
                   sb.AppendLine();
                   sb.AppendLine("<dl><dt>");
                   sb.AppendLine(Strings.RemovedFiles);
                   sb.AppendLine("</dt>");

                   var files = deleteFiles.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
                   foreach (var rawFile in files)
                   {
                       var file = rawFile.Trim();
                       if (string.IsNullOrEmpty(file)) continue;

                       TicketDeskFileStore.DeleteAttachment(file, ticketId.ToString(CultureInfo.InvariantCulture), false);
                       if (!FileOptimizer.IsGzipCompressed(file))
                       {
                           TicketDeskFileStore.DeleteAttachment(file + FileOptimizer.GzipMarkerExtension, ticketId.ToString(CultureInfo.InvariantCulture), false);
                       }
                       else
                       {
                           TicketDeskFileStore.DeleteAttachment(FileOptimizer.GetOriginalFileName(file), ticketId.ToString(CultureInfo.InvariantCulture), false);
                       }

                       sb.AppendLine(string.Format("<dd>    {0}</dd>", FileOptimizer.GetOriginalFileName(file)));
                   }
                   sb.AppendLine("</dl>");
               }
               var filesAdded = ticket.CommitPendingAttachments(tempId).ToArray();
               if (filesAdded.Any())
               {
                   sb.AppendLine();
                   sb.AppendLine("<dl><dt>");
                   sb.AppendLine(Strings.NewFiles);
                   sb.AppendLine("</dt>");

                   foreach (var file in filesAdded)
                   {
                       sb.AppendLine(string.Format("<dd>    {0}</dd>", file));
                   }
                   sb.AppendLine("</dl>");
               }
               comment = sb.ToString();

               //perform the simple business domain functions
               var domainActivityFn = Context.TicketActions.ModifyAttachments(comment);
               domainActivityFn(ticket);
           };

            return await PerformTicketAction(ticketId, activityFn, TicketActivity.ModifyAttachments);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Route("pass")]
        public async Task<ActionResult> Pass(int ticketId, [ModelBinder(typeof(SummernoteModelBinder))] string comment, string assignedTo, string priority, string dueDateAsString)
        {
            var ticket = await Context.Tickets.FindAsync(ticketId);
            if (ticket != null && !string.IsNullOrWhiteSpace(assignedTo))
            {
                var targetUser = await UserManager.FindByIdAsync(assignedTo);
                var desig = (targetUser?.DesignationName ?? "").Trim();
                if (desig.IndexOf("QA", StringComparison.OrdinalIgnoreCase) >= 0 && ticket.TicketStatus != TicketStatus.Resolved)
                {
                    ModelState.AddModelError("AssignedTo", "First mark ticket resolved then only you can pass to QA.");
                    return Json(new { success = false, message = "First mark ticket resolved then only you can pass to QA." });
                }
            }

            await ValidateDueDateForAssignmentAsync(ticketId, assignedTo, dueDateAsString);
            var activityFn = Context.TicketActions.Pass(comment, assignedTo, priority, dueDateAsString);
            return await PerformTicketAction(ticketId, activityFn, TicketActivity.Pass);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Route("reassign")]
        public async Task<ActionResult> ReAssign(int ticketId, [ModelBinder(typeof(SummernoteModelBinder))] string comment, string assignedTo, string priority, string dueDateAsString)
        {
            await ValidateDueDateForAssignmentAsync(ticketId, assignedTo, dueDateAsString);
            var activityFn = Context.TicketActions.ReAssign(comment, assignedTo, priority, dueDateAsString);
            return await PerformTicketAction(ticketId, activityFn, TicketActivity.ReAssign);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Route("request-more-info")]
        public async Task<ActionResult> RequestMoreInfo(int ticketId, [ModelBinder(typeof(SummernoteModelBinder))] string comment)
        {
            var activityFn = Context.TicketActions.RequestMoreInfo(comment);
            return await PerformTicketAction(ticketId, activityFn, TicketActivity.RequestMoreInfo);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Route("reopen")]
        public async Task<ActionResult> ReOpen(int ticketId, [ModelBinder(typeof(SummernoteModelBinder))] string comment, bool assignToMe = false)
        {
            var activityFn = Context.TicketActions.ReOpen(comment, assignToMe);
            return await PerformTicketAction(ticketId, activityFn, TicketActivity.ReOpen);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Route("resolve")]
        public async Task<ActionResult> Resolve(int ticketId, [ModelBinder(typeof(SummernoteModelBinder))] string comment)
        {
            var activityFn = Context.TicketActions.Resolve(comment);
            return await PerformTicketAction(ticketId, activityFn, TicketActivity.Resolve);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Route("supply-more-info")]
        public async Task<ActionResult> SupplyMoreInfo(int ticketId, [ModelBinder(typeof(SummernoteModelBinder))] string comment, bool? reactivate)
        {
            var rawValues = Request.Form.GetValues("reactivate");
            bool isReactivate = true; // default true as per requirement
            if (rawValues != null && rawValues.Length > 0)
            {
                isReactivate = rawValues.Any(v => string.Equals(v, "true", StringComparison.OrdinalIgnoreCase));
            }
            else if (reactivate.HasValue)
            {
                isReactivate = reactivate.Value;
            }

            var activityFn = Context.TicketActions.SupplyMoreInfo(comment, isReactivate);
            return await PerformTicketAction(ticketId, activityFn, TicketActivity.SupplyMoreInfo);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Route("take-over")]
        public async Task<ActionResult> TakeOver(
            int ticketId,
            [ModelBinder(typeof(SummernoteModelBinder))] string comment,
            string priority)
        {
            var currentUserId = User.Identity.GetUserId();
            await ValidateDueDateForAssignmentAsync(ticketId, currentUserId, null);
            var activityFn = Context.TicketActions.TakeOver(comment, priority);
            return await PerformTicketAction(ticketId, activityFn, TicketActivity.TakeOver);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Route("sub-ticket")]
        public async Task<ActionResult> SubTicket(
            int ticketId,
            int? projectId,
            string title,
            string details,
            string ticketType,
            string category,
            bool affectsCustomer,
            bool ApprovedTask,
            string dueDateAsString,
            string targetDateAsString,
            string receivedDateAsString,
            string resolutionDateAsString,
            decimal? estimatedDuration,
            decimal? actualDuration,
            [ModelBinder(typeof(SummernoteModelBinder))] string comment)
        {
            var currentUserId = User.Identity.GetUserId();

            var parentTicket = await Context.Tickets.FindAsync(ticketId);
            if (parentTicket == null)
            {
                return HttpNotFound();
            }

            var subTicket = new Ticket
            {
                ParentTicketId = parentTicket.TicketId,
                ProjectId = projectId ?? parentTicket.ProjectId,
                Title = title,
                Details = details.StripHtmlWhenEmpty(),
                TicketType = ticketType,
                Category = category,
                AffectsCustomer = affectsCustomer,
                ApprovedTask = ApprovedTask,
                TicketStatus = TicketStatus.Active,
                CreatedBy = currentUserId,
                CreatedDate = DateTimeOffset.Now,
                ApprovedDateTime = DateTimeOffset.Now,
                Owner = currentUserId,
                LastUpdateBy = currentUserId,
                LastUpdateDate = DateTimeOffset.Now,
                CurrentStatusSetBy = currentUserId,
                CurrentStatusDate = DateTimeOffset.Now,
                DueDateAsString = dueDateAsString,
                TargetDateAsString = targetDateAsString,
                ReceivedDateAsString = receivedDateAsString,
                ResolutionDateAsString = resolutionDateAsString,
                EstimatedDuration = estimatedDuration,
                ActualDuration = actualDuration
            };

            Context.Tickets.Add(subTicket);

            subTicket.TicketEvents.Add(
                TicketEvent.CreateActivityEvent(currentUserId, TicketActivity.Create, comment, null, null));

            parentTicket.TicketEvents.Add(
                TicketEvent.CreateActivityEvent(currentUserId, TicketActivity.SubTicket, comment, null, null));

            await Context.SaveChangesAsync();

            return RedirectToAction("Index", "Ticket", new { id = subTicket.TicketId });
        }

        [HttpPost]
        [Route("change-kanban-status")]
        public async Task<ActionResult> ChangeKanbanStatus(int ticketId, string newStatus)
        {
            var ticket = await Context.Tickets.FindAsync(ticketId);
            if (ticket == null)
            {
                return Json(new { success = false, message = "Ticket not found." });
            }

            var runningUser = await CheckActiveRunningTaskUserAsync(ticketId);
            if (!string.IsNullOrEmpty(runningUser))
            {
                return Json(new { success = false, message = $"Cannot change status because a task is currently running on this ticket by '{runningUser}'." });
            }

            if (string.Equals(newStatus, "live", StringComparison.OrdinalIgnoreCase))
            {
                string liveComment = "Moved ticket to Live via Kanban drag & drop.";
                try
                {
                    var liveActivityFn = Context.TicketActions.Live(liveComment, true);
                    ticket.PerformAction(liveActivityFn);
                    ticket.TargetDate = DateTimeOffset.Now;
                    await Context.SaveChangesAsync();
                    return Json(new { success = true, newStatus = "Live" });
                }
                catch (SecurityException ex)
                {
                    return Json(new { success = false, message = ex.Message });
                }
                catch (Exception ex)
                {
                    return Json(new { success = false, message = ex.Message });
                }
            }

            TicketStatus targetStatus;
            if (string.Equals(newStatus, "moreinfo", StringComparison.OrdinalIgnoreCase))
            {
                targetStatus = TicketStatus.MoreInfo;
            }
            else if (!Enum.TryParse(newStatus, true, out targetStatus))
            {
                return Json(new { success = false, message = "Invalid status specified." });
            }

            if (ticket.IsLive)
            {
                ticket.IsLive = false;
                ticket.TargetDate = null;
            }

            if (ticket.TicketStatus == targetStatus && !ticket.IsLive)
            {
                return Json(new { success = true, newStatus = ticket.TicketStatus.ToString() });
            }

            var currentUserId = User.Identity.GetUserId();
            var prevStatus = ticket.TicketStatus;

            ticket.TicketStatus = targetStatus;
            ticket.CurrentStatusDate = DateTimeOffset.Now;
            ticket.CurrentStatusSetBy = currentUserId;
            ticket.LastUpdateDate = DateTimeOffset.Now;
            ticket.LastUpdateBy = currentUserId;

            string comment = $"Status changed from {prevStatus} to {targetStatus} via Kanban drag & drop.";

            try
            {
                Action<Ticket> activityFn = null;
                switch (targetStatus)
                {
                    case TicketStatus.Hold:
                        activityFn = Context.TicketActions.Hold(comment);
                        break;

                    case TicketStatus.MoreInfo:
                        activityFn = Context.TicketActions.RequestMoreInfo(comment);
                        break;

                    case TicketStatus.Resolved:
                        activityFn = Context.TicketActions.Resolve(comment);
                        break;

                    case TicketStatus.Closed:
                        if (prevStatus == TicketStatus.Resolved)
                        {
                            activityFn = Context.TicketActions.Close(comment);
                        }
                        else
                        {
                            activityFn = Context.TicketActions.ForceClose(comment);
                        }
                        break;

                    case TicketStatus.Active:
                        if (prevStatus == TicketStatus.MoreInfo)
                        {
                            activityFn = Context.TicketActions.SupplyMoreInfo(comment, true);
                        }
                        else if (prevStatus == TicketStatus.Hold)
                        {
                            if (!Context.TicketActions.IsTicketActivityValid(ticket, TicketActivity.Hold))
                            {
                                throw new SecurityException("User is not authorized to perform this activity.");
                            }
                            activityFn = null;
                        }
                        else
                        {
                            activityFn = Context.TicketActions.ReOpen(comment, false);
                        }
                        break;
                }

                if (activityFn != null)
                {
                    ticket.PerformAction(activityFn);
                }
                else
                {
                    ticket.TicketStatus = targetStatus;
                    ticket.CurrentStatusDate = DateTimeOffset.Now;
                    ticket.CurrentStatusSetBy = currentUserId;
                    ticket.LastUpdateDate = DateTimeOffset.Now;
                    ticket.LastUpdateBy = currentUserId;
                    ticket.TicketEvents.Add(TicketEvent.CreateActivityEvent(currentUserId, TicketActivity.AddComment, comment, null, null));
                }

                await Context.SaveChangesAsync();
                return Json(new { success = true, newStatus = ticket.TicketStatus.ToString() });
            }
            catch (SecurityException ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        private async Task<string> CheckActiveRunningTaskUserAsync(int ticketId)
        {
            var activeTask = await Context.TaskRuns
                .Where(r => r.TicketId == ticketId && r.Status == "Running")
                .FirstOrDefaultAsync();

            if (activeTask != null)
            {
                var userManager = DependencyResolver.Current.GetService<TicketDeskUserManager>();
                if (userManager != null)
                {
                    var userInfo = userManager.InfoCache?.GetUserInfo(activeTask.StartedBy) ?? userManager.GetUserInfo(activeTask.StartedBy);
                    return userInfo?.DisplayName ?? activeTask.StartedBy;
                }
                return activeTask.StartedBy;
            }
            return null;
        }

        private async Task<ActionResult> PerformTicketAction(int ticketId, Action<Ticket> activityFn, TicketActivity activity)
        {
            var ticket = await Context.Tickets.FindAsync(ticketId);
            if (ticket == null)
            {
                return HttpNotFound();
            }

            // Block assignment or status-altering activities if a task is currently running on this ticket
            var assignmentOrStatusActivities = new[]
            {
                TicketActivity.Assign,
                TicketActivity.Pass,
                TicketActivity.ReAssign,
                TicketActivity.TakeOver,
                TicketActivity.GiveUp,
                TicketActivity.Close,
                TicketActivity.ForceClose,
                TicketActivity.Resolve,
                TicketActivity.Hold,
                TicketActivity.UnHold,
                TicketActivity.ReOpen
            };

            if (assignmentOrStatusActivities.Contains(activity))
            {
                var runningUser = await CheckActiveRunningTaskUserAsync(ticketId);
                if (!string.IsNullOrEmpty(runningUser))
                {
                    ModelState.AddModelError("", $"Cannot perform '{activity.GetDisplayName()}' because a task is currently running on this ticket by '{runningUser}'. Please ask '{runningUser}' to stop their task first.");
                }
            }

            if (activity == TicketActivity.EditTicketInfo)
            {
                TryValidateModel(ticket);
            }

            if (ModelState.IsValid)
            {
                try
                {
                    ticket.PerformAction(activityFn);
                    await Context.SaveChangesAsync(); // save changes catches lastupdatedby and date automatically
                    return new EmptyResult(); // standard success case
                }
                catch (SecurityException ex)
                {
                    ModelState.AddModelError("Security", ex.Message);
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", ex.Message);
                }
            }

            // fail case, return the view and let the client/view sort out the errors
            ViewBag.CommentRequired = activity.IsCommentRequired();
            ViewBag.Activity = activity;
            ViewBag.IsEditorDefaultHtml = Context.TicketDeskSettings.ClientSettings.GetDefaultTextEditorType() == "summernote";

            return PartialView("_ActivityForm", ticket);
        }

        private async Task<int> GetActiveTicketCountForUserAsync(string userId)
        {
            var activeStatuses = new[]
            {
                TicketStatus.Active,
                TicketStatus.MoreInfo,
                TicketStatus.Hold
                };

            return await Context.Tickets
            .Where(t => t.AssignedTo.Contains(userId)
            && activeStatuses.Contains(t.TicketStatus)
            && t.TicketType == "NewRequirement")
            .CountAsync();
        }

        private async Task ValidateDueDateForAssignmentAsync(int ticketId, string assignedTo, string dueDateAsString)
        {
            if (!string.IsNullOrEmpty(assignedTo))
            {
                var ticket = await Context.Tickets.FindAsync(ticketId);
                var currentUserId = User.Identity.GetUserId();

                var manager = new TicketManager();
                int isAllow = await manager.GetIsAllowAsync(ticketId, assignedTo, currentUserId);

                if (isAllow == 0)
                {
                    string assigneeName = Context.SecurityProvider.GetUserDisplayName(assignedTo);
                    string errorMessage = string.Format("'{0}' already has 3 active tasks assigned",
                        string.IsNullOrWhiteSpace(assigneeName) ? assignedTo : assigneeName);
                    ModelState.AddModelError("AssignedTo", errorMessage);
                    ModelState.AddModelError("", errorMessage);
                    return;
                }

                // --- END ---
                bool isAdmin = Context.SecurityProvider.IsTdAdministrator || User.IsInRole("TdAdministrators") || User.IsInRole("Administrator") || User.IsInRole("Admin");
                if (!isAdmin)
                {
                    if (ticket != null)
                    {
                        // Check 12-day limit ONLY if approx completed date is not yet set (currently null)
                        if (!ticket.DueDate.HasValue)
                        {
                            if (string.IsNullOrWhiteSpace(dueDateAsString))
                            {
                                ModelState.AddModelError("DueDateAsString", "Approx Completed date is required when assigning a ticket.");
                            }
                            else
                            {
                                DateTime parsedDueDate;
                                string[] formats = new[] { "dd/MM/yyyy", "d/M/yyyy", "MM/dd/yyyy", "M/d/yyyy", "yyyy-MM-dd" };
                                bool isParsed = DateTime.TryParseExact(dueDateAsString, formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out parsedDueDate)
                                                || DateTime.TryParse(dueDateAsString, out parsedDueDate);

                                if (isParsed)
                                {
                                    // 1. Enforce Sunday & Holiday Master check for EVERY assignment date
                                    if (parsedDueDate.DayOfWeek == DayOfWeek.Sunday)
                                    {
                                        ModelState.AddModelError("DueDateAsString", "Selected completion date falls on a Sunday. Please select a working day.");
                                    }
                                    else
                                    {
                                        var targetDate = parsedDueDate.Date;
                                        bool isHoliday = await Context.Mst_Holidays
                                            .AnyAsync(h => h.IsActive &&
                                                           DbFunctions.DiffDays(DbFunctions.TruncateTime(h.HolidayDate), targetDate) >= 0 &&
                                                           DbFunctions.DiffDays(DbFunctions.TruncateTime(h.HolidayDate), targetDate) < (int)h.Days);
                                        if (isHoliday)
                                        {
                                            ModelState.AddModelError("DueDateAsString", string.Format("Selected completion date ({0}) is a registered Company Holiday. Please select a working day.", parsedDueDate.ToString("dd/MM/yyyy")));
                                        }
                                    }

                                    // 2. Check 12-day limit for non-admin
                                    DateTime baseDate = ticket.ApprovedDateTime.HasValue
                                        ? ticket.ApprovedDateTime.Value.Date
                                        : ticket.CreatedDate.Date;

                                    DateTime maxAllowedDate = baseDate.AddDays(12);
                                    if (parsedDueDate.Date > maxAllowedDate)
                                    {
                                        string baseDateLabel = ticket.ApprovedDateTime.HasValue ? "Approved Date" : "Created Date";
                                        ModelState.AddModelError("DueDateAsString", string.Format("Approx Completed date cannot be more than 12 days from {0} (Maximum allowed date: {1}).", baseDateLabel, maxAllowedDate.ToString("dd/MM/yyyy")));
                                    }
                                }
                            }
                        }
                    }
                }
            }
        }
    }
}