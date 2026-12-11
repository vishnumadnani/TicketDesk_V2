using Microsoft.AspNet.Identity;
using System;
using System.Data.Entity;
using System.Linq;
using System.Threading.Tasks;
using System.Web.Mvc;
using TicketDesk.Domain;
using TicketDesk.Domain.Model;
using TicketDesk.Web.Client.Infrastructure.Filters;
using TicketDesk.Web.Identity;

namespace TicketDesk.Web.Client.Controllers
{
    [Authorize]
    [RoutePrefix("notifications")]
    public class NotificationController : Controller
    {
        private TdDomainContext Context { get; set; }

        public NotificationController(TdDomainContext context)
        {
            Context = context;
        }

        [HttpGet]
        [Route("get-unread")]
        public async Task<JsonResult> GetUnread(DateTime? fromDate = null, DateTime? toDate = null, int statusFilter = 2)
        {
            var userId = User.Identity.GetUserId();
            var userName = User.Identity.Name;
            bool isAdmin = User.IsInRole("TdAdministrators") || User.IsInRole("Administrator") || User.IsInRole("Admin") || string.Equals(userName, "admin", StringComparison.OrdinalIgnoreCase);

            // If user has no notifications in tblNotification yet, auto-populate from existing ticket activity history
            bool hasUserNotifications = await Context.Notifications.AnyAsync(n => n.UserID == userId || (userName != null && n.UserID == userName));
            if (!hasUserNotifications)
            {
                try
                {
                    var pastEvents = await (from te in Context.TicketEvents
                                            join t in Context.Tickets on te.TicketId equals t.TicketId
                                            where (t.Owner == userId || t.AssignedTo == userId || t.CreatedBy == userId || (userName != null && (t.Owner == userName || t.AssignedTo == userName || t.CreatedBy == userName))) || isAdmin
                                            orderby te.EventDate descending
                                            select new
                                            {
                                                te.TicketId,
                                                te.EventBy,
                                                te.ForActivity,
                                                te.Comment,
                                                te.EventDescription,
                                                Date = te.EventDate
                                            })
                                            .Take(30)
                                            .ToListAsync();

                    if (pastEvents.Any())
                    {
                        var userManager = DependencyResolver.Current.GetService<TicketDeskUserManager>();
                        foreach (var ev in pastEvents)
                        {
                            var userInfo = userManager != null ? (userManager.InfoCache?.GetUserInfo(ev.EventBy) ?? userManager.GetUserInfo(ev.EventBy)) : null;
                            var displayName = userInfo != null ? userInfo.DisplayName : ev.EventBy;
                            var cleanDesc = CleanNotificationDescription(ev.Comment);
                            if (string.IsNullOrEmpty(cleanDesc))
                            {
                                cleanDesc = ev.EventDescription ?? ev.ForActivity.ToString();
                            }

                            Context.Notifications.Add(new Notification
                            {
                                TicketID = ev.TicketId,
                                UserID = userId ?? userName ?? "admin",
                                UserName = displayName,
                                NotiDescription = cleanDesc,
                                NotificationDate = ev.Date.DateTime,
                                IsRead = 0 // show as unread so user sees them
                            });
                        }
                        await Context.SaveChangesAsync();
                    }
                }
                catch { }
            }

            var query = Context.Notifications.Where(n => n.UserID == userId || (userName != null && n.UserID == userName) || (isAdmin && (n.UserID == "admin" || n.UserID == null || n.UserID == "")));

            // Status filter: 0 = Unread only, 1 = Read only, 2 = All (read and unread)
            if (statusFilter == 0)
            {
                query = query.Where(n => n.IsRead == 0);
            }
            else if (statusFilter == 1)
            {
                query = query.Where(n => n.IsRead == 1);
            }

            if (fromDate.HasValue)
            {
                var start = fromDate.Value.Date;
                query = query.Where(n => n.NotificationDate >= start);
            }
            if (toDate.HasValue)
            {
                var end = toDate.Value.Date.AddDays(1); // include the whole day
                query = query.Where(n => n.NotificationDate < end);
            }

            var list = await (from n in query
                              join t in Context.Tickets on n.TicketID equals t.TicketId into nt
                              from t in nt.DefaultIfEmpty()
                              join p in Context.Projects on t.ProjectId equals p.ProjectId into tp
                              from p in tp.DefaultIfEmpty()
                              join m in Context.MstModules on t.ModuleID equals (int?)m.ID into tm
                              from m in tm.DefaultIfEmpty()
                              orderby n.NotificationDate descending
                              select new
                              {
                                  n.NotificationID,
                                  n.TicketID,
                                  n.UserName,
                                  n.NotiDescription,
                                  n.IsRead,
                                  Date = n.NotificationDate,
                                  ProjectName = p != null ? p.ProjectName : string.Empty,
                                  TaskModule = m != null ? m.Name : string.Empty,
                                  TicketTitle = t != null ? t.Title : string.Empty,
                                  TicketStatus = t != null ? (TicketStatus?)t.TicketStatus : null,
                                  AssignedTo = t != null ? t.AssignedTo : string.Empty,
                                  Owner = t != null ? t.Owner : string.Empty
                              })
                              .Take(100) // Allow viewing more history
                              .ToListAsync();

            var userMgr = DependencyResolver.Current.GetService<TicketDeskUserManager>();

            var formattedList = list.Select(n =>
            {
                string cleanDesc = CleanNotificationDescription(n.NotiDescription);
                bool isTeam = !string.IsNullOrEmpty(cleanDesc) && cleanDesc.StartsWith("[TEAM]");
                bool isLeave = !isTeam && (n.TicketID == 0 || (!string.IsNullOrEmpty(cleanDesc) && cleanDesc.StartsWith("[LV-")));
                string title = n.TicketTitle;
                string status = n.TicketStatus.HasValue ? (n.TicketStatus.Value == TicketStatus.MoreInfo ? "More Info" : n.TicketStatus.Value.ToString()) : string.Empty;
                string projectName = n.ProjectName ?? string.Empty;
                int leaveAppId = 0;

                if (isTeam)
                {
                    projectName = "Team & Hierarchy";
                    status = "Assigned";
                    var dashIdx = cleanDesc.IndexOf(" - ");
                    if (dashIdx > 0)
                    {
                        title = cleanDesc.Substring(6, dashIdx - 6).Trim();
                        cleanDesc = cleanDesc.Substring(dashIdx + 3).Trim();
                    }
                    else
                    {
                        title = "Team Assignment";
                        cleanDesc = cleanDesc.Replace("[TEAM]", "").Trim();
                    }
                }
                else if (isLeave)
                {
                    projectName = "Leave Management";
                    // Extract leave ID and title if encoded like "[LV-38] Leave Application Approved (LV-2026-00038) - Your leave..."
                    var m = System.Text.RegularExpressions.Regex.Match(cleanDesc, @"^\[LV-(?:[0-9]{4}-)?0*(\d+)\]\s*(.+?)\s*-\s*(.*)$");
                    if (m.Success)
                    {
                        int.TryParse(m.Groups[1].Value, out leaveAppId);
                        title = m.Groups[2].Value.Trim();
                        cleanDesc = m.Groups[3].Value.Trim();
                    }
                    else
                    {
                        // Fallback match for any [LV-...] prefix
                        var mFallback = System.Text.RegularExpressions.Regex.Match(cleanDesc, @"^\[LV-([^\]]+)\]\s*(.*)$");
                        if (mFallback.Success)
                        {
                            var numMatch = System.Text.RegularExpressions.Regex.Match(mFallback.Groups[1].Value, @"\d+$");
                            if (numMatch.Success)
                            {
                                int.TryParse(numMatch.Value, out leaveAppId);
                            }
                            var rest = mFallback.Groups[2].Value.Trim();
                            var dashIdx = rest.IndexOf(" - ");
                            if (dashIdx > 0)
                            {
                                title = rest.Substring(0, dashIdx).Trim();
                                cleanDesc = rest.Substring(dashIdx + 3).Trim();
                            }
                            else
                            {
                                title = rest;
                            }
                        }
                        else
                        {
                            title = "Leave Application";
                        }
                    }

                    if (cleanDesc.IndexOf("Approved", StringComparison.OrdinalIgnoreCase) >= 0 || title.IndexOf("Approved", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        status = "Approved";
                    }
                    else if (cleanDesc.IndexOf("Reject", StringComparison.OrdinalIgnoreCase) >= 0 || title.IndexOf("Reject", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        status = "Rejected";
                    }
                    else
                    {
                        status = "Pending";
                    }
                }
                else
                {
                    if (string.IsNullOrWhiteSpace(title))
                    {
                        title = "Ticket #" + n.TicketID;
                    }
                }

                string pocUserId = !string.IsNullOrEmpty(n.AssignedTo) ? n.AssignedTo : n.Owner;
                string pocName = string.Empty;
                if (!isLeave && !isTeam && !string.IsNullOrEmpty(pocUserId))
                {
                    var userInfo = userMgr != null ? (userMgr.InfoCache?.GetUserInfo(pocUserId) ?? userMgr.GetUserInfo(pocUserId)) : null;
                    pocName = userInfo != null ? userInfo.DisplayName : pocUserId;
                }

                return new
                {
                    n.NotificationID,
                    n.TicketID,
                    n.UserName,
                    NotiDescription = cleanDesc,
                    n.IsRead,
                    ProjectName = projectName,
                    TaskModule = isLeave ? string.Empty : (n.TaskModule ?? string.Empty),
                    TicketTitle = title,
                    Status = status,
                    RawDate = n.Date.ToString("yyyy-MM-ddTHH:mm:ss.fff"),
                    FormattedDate = n.Date.ToString("dd/MM/yyyy hh:mm tt"),
                    PocName = pocName,
                    NotificationType = isTeam ? "Team" : (isLeave ? "Leave" : "Ticket"),
                    LeaveAppId = leaveAppId
                };
            }).ToList();

            return Json(new { success = true, data = formattedList }, JsonRequestBehavior.AllowGet);
        }

        private static string CleanNotificationDescription(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
                return string.Empty;

            // 1. Replace <br>, </p> with space
            var withBreaks = System.Text.RegularExpressions.Regex.Replace(
                raw, @"<\s*br\s*/?>|</\s*p\s*>", " ", System.Text.RegularExpressions.RegexOptions.IgnoreCase);

            // 2. Strip remaining HTML tags
            var noTags = System.Text.RegularExpressions.Regex.Replace(withBreaks, "<.*?>", string.Empty);

            // 3. Decode HTML entities (e.g. &nbsp; -> space, &amp; -> &, &lt; -> <)
            var decoded = System.Net.WebUtility.HtmlDecode(noTags);

            // 4. Double decode if entities were double-encoded (e.g. &amp;nbsp; -> &nbsp; -> space)
            decoded = System.Net.WebUtility.HtmlDecode(decoded);

            // 5. Clean up extra whitespace and non-breaking space characters
            decoded = decoded.Replace('\u00A0', ' ');
            var clean = System.Text.RegularExpressions.Regex.Replace(decoded, @"\s+", " ");

            return clean.Trim();
        }

        [HttpPost]
        [Route("mark-read")]
        public async Task<JsonResult> MarkRead(int id)
        {
            var userId = User.Identity.GetUserId();
            var userName = User.Identity.Name;
            var notification = await Context.Notifications.FirstOrDefaultAsync(n => n.NotificationID == id && (n.UserID == userId || (userName != null && n.UserID == userName)));
            if (notification != null)
            {
                notification.IsRead = 1;
                await Context.SaveChangesAsync();
                return Json(new { success = true });
            }
            return Json(new { success = false, message = "Notification not found" });
        }

        [HttpPost]
        [Route("mark-unread")]
        public async Task<JsonResult> MarkUnread(int id)
        {
            var userId = User.Identity.GetUserId();
            var userName = User.Identity.Name;
            var notification = await Context.Notifications.FirstOrDefaultAsync(n => n.NotificationID == id && (n.UserID == userId || (userName != null && n.UserID == userName)));
            if (notification != null)
            {
                notification.IsRead = 0;
                await Context.SaveChangesAsync();
                return Json(new { success = true });
            }
            return Json(new { success = false, message = "Notification not found" });
        }

        [HttpPost]
        [Route("mark-all-read")]
        public async Task<JsonResult> MarkAllRead()
        {
            var userId = User.Identity.GetUserId();
            var userName = User.Identity.Name;
            var notifications = await Context.Notifications.Where(n => (n.UserID == userId || (userName != null && n.UserID == userName)) && n.IsRead == 0).ToListAsync();
            foreach (var noti in notifications)
            {
                noti.IsRead = 1;
            }
            await Context.SaveChangesAsync();
            return Json(new { success = true, count = notifications.Count });
        }
    }
}