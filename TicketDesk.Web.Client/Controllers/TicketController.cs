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

using DocumentFormat.OpenXml.EMMA;
using Microsoft.AspNet.Identity;
using System;
using System.Data.Entity;
using System.Data.Entity.Validation;
using System.Globalization;
using System.Linq;
using System.Runtime.Caching;
using System.Threading.Tasks;
using System.Web.Mvc;
using TicketDesk.Domain;
using TicketDesk.Domain.Model;
using TicketDesk.IO;
using TicketDesk.Localization.Controllers;
using TicketDesk.Web.Client.Infrastructure.Filters;
using TicketDesk.Web.Identity;

namespace TicketDesk.Web.Client.Controllers
{
    /// <summary>
    /// Class TicketController.
    /// </summary>
    [RoutePrefix("ticket")]
    [Route("{action=index}")]
    //[TdAuthorize(Roles = "TdInternalUsers,TdHelpDeskUsers,TdAdministrators,TdDeveloper")]
    [VgAuthorization]
    public class TicketController : Controller
    {
        private static readonly MemoryCache RecentTicketSubmissions = MemoryCache.Default;
        private static readonly object SubmissionLock = new object();

        private TdDomainContext Context { get; set; }

        public TicketController(TdDomainContext context)
        {
            Context = context;
        }

        public RedirectToRouteResult Index()
        {
            return RedirectToAction("Index", "TicketCenter");
        }

        [Route("{id:int}")]
        public async Task<ActionResult> Index(int id, string FromList = "")
        {
            var model = await Context.Tickets.Include(t => t.TicketSubscribers).FirstOrDefaultAsync(t => t.TicketId == id);
            if (model == null)
            {
                return RedirectToAction("Index", "TicketCenter");
            }
            ViewBag.IsEditorDefaultHtml = Context.TicketDeskSettings.ClientSettings.GetDefaultTextEditorType() == "summernote";
            if (string.IsNullOrEmpty(FromList) && Request?.UrlReferrer != null)
            {
                var refPath = Request.UrlReferrer.AbsolutePath.ToLowerInvariant();
                if (refPath.Contains("/reports"))
                {
                    FromList = "reports";
                }
                else if (refPath.Contains("/tickets/"))
                {
                    var segs = refPath.Split(new[] { '/' }, StringSplitOptions.RemoveEmptyEntries);
                    var tIdx = Array.IndexOf(segs, "tickets");
                    if (tIdx != -1 && segs.Length > tIdx + 1)
                    {
                        var candidate = segs[tIdx + 1];
                        if (!string.Equals(candidate, "pageList", StringComparison.OrdinalIgnoreCase) &&
                            !string.Equals(candidate, "filterList", StringComparison.OrdinalIgnoreCase) &&
                            !string.Equals(candidate, "sortList", StringComparison.OrdinalIgnoreCase))
                        {
                            FromList = candidate;
                        }
                    }
                }
            }
            ViewBag.FromList = !string.IsNullOrEmpty(FromList) ? FromList : null;

            if (model.ModuleID.HasValue)
            {
                var module = await Context.MstModules.FirstOrDefaultAsync(m => m.ID == model.ModuleID.Value);
                ViewBag.ModuleName = module != null ? module.Name : null;
            }

            var userId = User.Identity.GetUserId();
            var runs = await Context.TaskRuns.Where(r => r.TicketId == id).ToListAsync();
            var activeRun = runs.FirstOrDefault(r => r.Status == "Running");
            ViewBag.IsTaskRunning = activeRun != null;
            ViewBag.IsMyTaskRunning = activeRun != null && activeRun.StartedBy == userId;
            ViewBag.ActiveRun = activeRun;
            ViewBag.HasBeenStarted = runs.Any();

            var lastRun = activeRun ?? runs.OrderByDescending(r => r.StartDateTime).FirstOrDefault();
            ViewBag.LastRun = lastRun;
            ViewBag.TaskRuns = runs;

            double totalSeconds = 0;
            foreach (var run in runs)
            {
                var end = run.StopDateTime ?? DateTime.Now;
                totalSeconds += (end - run.StartDateTime).TotalSeconds;
            }
            var duration = TimeSpan.FromSeconds(totalSeconds);
            string formattedDuration;
            if (duration.TotalDays >= 1)
            {
                var days = (int)duration.TotalDays;
                formattedDuration = days == 1 ? "1 day" : string.Format("{0} days", days);
            }
            else if (duration.TotalHours >= 1)
            {
                var hours = (int)duration.TotalHours;
                formattedDuration = hours == 1 ? "1 hour" : string.Format("{0} hours", hours);
            }
            else if (duration.TotalMinutes >= 1)
            {
                var minutes = (int)duration.TotalMinutes;
                formattedDuration = minutes == 1 ? "1 minute" : string.Format("{0} minutes", minutes);
            }
            else
            {
                var seconds = (int)duration.TotalSeconds;
                formattedDuration = seconds == 1 ? "1 second" : string.Format("{0} seconds", seconds);
            }
            ViewBag.WorkDuration = formattedDuration;
            ViewBag.TotalSeconds = totalSeconds;

            return View(model);
        }

        [Route("new")]
        public async Task<ActionResult> New()
        {
            var model = new Ticket
            {
                Owner = Context.SecurityProvider.CurrentUserId,
                IsHtml = Context.TicketDeskSettings.ClientSettings.GetDefaultTextEditorType() == "summernote"
            };

            // First determine ProjectId
            await SetProjectInfoForModelAsync(model);

            // Then load tickets for selected project
            var ticketList = await Context.Tickets
                .Where(t => t.ProjectId == model.ProjectId)
                .OrderByDescending(t => t.TicketId)
                .Select(t => new
                {
                    Value = t.TicketId,
                    Text = t.TicketId + " - " + t.Title
                })
                .ToListAsync();

            ViewBag.TicketlistView = new SelectList(
                ticketList,
                "Value",
                "Text"
            );

            var moduleList = await Context.MstModules
                .Where(m => m.ProjectID == model.ProjectId)
                .Select(n => new
                {
                    Value = n.ID + "|" + n.ProjectID,
                    Text = n.Name
                })
                .ToListAsync();

            ViewBag.moduleList = new SelectList(
                moduleList,
                "Value",
                "Text"
            );

            ViewBag.TempId = Guid.NewGuid();
            ViewBag.HasSubTicket = TicketApprovalContext.HasSubTicket ?? false;

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [ValidateOnlyIncomingValues]
        [ValidateInput(false)]
        [Route("new")]
        public async Task<ActionResult> New(Ticket ticket, Guid tempId)
        {
            if (string.IsNullOrEmpty(ticket.CreatedBy))
            {
                ticket.CreatedBy = Context.SecurityProvider.CurrentUserId;
            }
            if (string.IsNullOrEmpty(ticket.Owner))
            {
                ticket.Owner = Context.SecurityProvider.CurrentUserId;
            }
            if (string.IsNullOrEmpty(ticket.CurrentStatusSetBy))
            {
                ticket.CurrentStatusSetBy = Context.SecurityProvider.CurrentUserId;
            }
            if (string.IsNullOrEmpty(ticket.LastUpdateBy))
            {
                ticket.LastUpdateBy = Context.SecurityProvider.CurrentUserId;
            }
            if (!ticket.ReceivedDate.HasValue)
            {
                ticket.ReceivedDate = DateTimeOffset.Now;
            }

            // Deduplication Check (tempId & content key)
            string tempSubmissionKey = (tempId != Guid.Empty) ? $"td_temp_{tempId}" : null;
            string contentSubmissionKey = $"td_content_{ticket.ProjectId}_{ticket.Title?.Trim().ToLowerInvariant()}_{ticket.CreatedBy}";

            lock (SubmissionLock)
            {
                if (!string.IsNullOrEmpty(tempSubmissionKey))
                {
                    var cachedTicketId = RecentTicketSubmissions.Get(tempSubmissionKey);
                    if (cachedTicketId != null)
                    {
                        int existingId = (int)cachedTicketId;
                        if (existingId > 0)
                        {
                            if (Request.IsAjaxRequest())
                            {
                                return Json(new { success = true, ticketId = existingId });
                            }
                            return RedirectToAction("Index", new { id = existingId });
                        }
                    }
                }

                var cachedContentTicketId = RecentTicketSubmissions.Get(contentSubmissionKey);
                if (cachedContentTicketId != null)
                {
                    int existingId = (int)cachedContentTicketId;
                    if (existingId > 0)
                    {
                        if (Request.IsAjaxRequest())
                        {
                            return Json(new { success = true, ticketId = existingId });
                        }
                        return RedirectToAction("Index", new { id = existingId });
                    }
                }
            }

            if (ticket.IsHtml)
            {
                ticket.Details = ticket.Details.StripHtmlWhenEmpty();
                if (string.IsNullOrEmpty(ticket.Details))
                {
                    ModelState.AddModelError("Details", Strings.RequiredField);
                }
            }
            if (ModelState.IsValid)
            {
                try
                {
                    if (await CreateTicketAsync(ticket, tempId))
                    {
                        lock (SubmissionLock)
                        {
                            if (!string.IsNullOrEmpty(tempSubmissionKey))
                            {
                                RecentTicketSubmissions.Set(tempSubmissionKey, ticket.TicketId, new CacheItemPolicy { SlidingExpiration = TimeSpan.FromMinutes(5) });
                            }
                            RecentTicketSubmissions.Set(contentSubmissionKey, ticket.TicketId, new CacheItemPolicy { AbsoluteExpiration = DateTimeOffset.Now.AddSeconds(15) });
                        }

                        if (Request.IsAjaxRequest())
                        {
                            return Json(new { success = true, ticketId = ticket.TicketId });
                        }
                        return RedirectToAction("Index", new { id = ticket.TicketId });
                    }
                }
                catch (DbEntityValidationException ex)
                {
                    var errorMessages = ex.EntityValidationErrors
                        .SelectMany(x => x.ValidationErrors)
                            .Select(x => $"{x.PropertyName}: {x.ErrorMessage}");
                    var fullErrorMessage = string.Join("; ", errorMessages);
                    if (Request.IsAjaxRequest())
                    {
                        return Json(new { success = false, message = fullErrorMessage });
                    }
                    var exceptionMessage = string.Concat(ex.Message, " Validation errors are: ", fullErrorMessage);
                    throw new DbEntityValidationException(exceptionMessage, ex.EntityValidationErrors);
                }
                catch (Exception ex)
                {
                    if (Request.IsAjaxRequest())
                    {
                        return Json(new { success = false, message = ex.Message });
                    }
                    throw;
                }
            }

            if (Request.IsAjaxRequest())
            {
                var errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).Where(e => !string.IsNullOrEmpty(e)).ToList();
                return Json(new { success = false, message = string.Join("; ", errors) });
            }

            var moduleList = await Context.MstModules
                .Where(m => m.ProjectID == ticket.ProjectId)
                .Select(n => new
                {
                    Value = n.ID + "|" + n.ProjectID,
                    Text = n.Name
                })
                .ToListAsync();

            ViewBag.moduleList = new SelectList(
                moduleList,
                "Value",
                "Text"
            );

            ViewBag.TempId = tempId;
            await SetProjectInfoForModelAsync(ticket);
            return View(ticket);
        }

        [Route("ticket-files")]
        [OverrideAuthorization]
        [Authorize]
        public ActionResult TicketFiles(int ticketId)
        {
            //WARNING! This is also used as a child action and cannot be made async in MVC 5
            var attachments = TicketDeskFileStore.ListAttachmentInfo(ticketId.ToString(CultureInfo.InvariantCulture), false);
            ViewBag.TicketId = ticketId;
            return PartialView("_TicketFiles", attachments);
        }

        ///Added by sankar 17-07-2026
        [Route("ticket-subtickets")]
        [OverrideAuthorization]
        [Authorize]
        public ActionResult SubTickets(int ticketId)
        {
            var childTickets = Context.Tickets
                .Where(t => t.ParentTicketId == ticketId)
                .OrderByDescending(t => t.CreatedDate)
                .ToList();
            ViewBag.TicketId = ticketId;

            return PartialView("_SubTickets", childTickets);
        }

        [HttpPost]
        [Route("ticket-add-link")]
        [OverrideAuthorization]
        [Authorize]
        public async Task<ActionResult> AddLink(int ticketId, string title, string url)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(title))
                {
                    return Json(new { success = false, message = "Link Title is required." });
                }

                var parentTicket = await Context.Tickets.FindAsync(ticketId);
                if (parentTicket == null)
                {
                    return Json(new { success = false, message = "Ticket not found." });
                }

                var currentUserId = Context.SecurityProvider.CurrentUserId;
                if (string.IsNullOrEmpty(currentUserId))
                {
                    currentUserId = User.Identity.GetUserId();
                }
                if (string.IsNullOrEmpty(currentUserId))
                {
                    currentUserId = parentTicket.CreatedBy;
                }
                if (string.IsNullOrEmpty(currentUserId))
                {
                    currentUserId = "admin";
                }

                var linkUrl = !string.IsNullOrWhiteSpace(url) ? url.Trim() : title.Trim();
                if (!linkUrl.StartsWith("http://", StringComparison.OrdinalIgnoreCase) && 
                    !linkUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase) &&
                    (linkUrl.Contains(".") || linkUrl.Contains("/")))
                {
                    linkUrl = "https://" + linkUrl;
                }

                var subTicket = new Ticket
                {
                    ParentTicketId = parentTicket.TicketId,
                    ProjectId = parentTicket.ProjectId,
                    Title = title.Trim(),
                    Details = linkUrl,
                    TicketType = !string.IsNullOrEmpty(parentTicket.TicketType) ? parentTicket.TicketType : "Problem",
                    Category = !string.IsNullOrEmpty(parentTicket.Category) ? parentTicket.Category : "General",
                    AffectsCustomer = false,
                    TicketStatus = TicketStatus.Active,
                    CreatedBy = currentUserId,
                    CreatedDate = DateTimeOffset.Now,
                    Owner = currentUserId,
                    LastUpdateBy = currentUserId,
                    LastUpdateDate = DateTimeOffset.Now,
                    CurrentStatusSetBy = currentUserId,
                    CurrentStatusDate = DateTimeOffset.Now,
                    IsHtml = false
                };

                Context.Tickets.Add(subTicket);
                await Context.SaveChangesAsync();

                return Json(new { success = true, subTicketId = subTicket.TicketId });
            }
            catch (DbEntityValidationException ex)
            {
                var errorMessages = ex.EntityValidationErrors
                    .SelectMany(x => x.ValidationErrors)
                    .Select(x => $"{x.PropertyName}: {x.ErrorMessage}");
                return Json(new { success = false, message = string.Join("; ", errorMessages) });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpPost]
        [Route("ticket-update-link")]
        [OverrideAuthorization]
        [Authorize]
        public async Task<ActionResult> UpdateLink(int subTicketId, string title, string url)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(title))
                {
                    return Json(new { success = false, message = "Link Title is required." });
                }

                var subTicket = await Context.Tickets.FindAsync(subTicketId);
                if (subTicket == null)
                {
                    return Json(new { success = false, message = "Link not found." });
                }

                var currentUserId = Context.SecurityProvider.CurrentUserId;
                if (string.IsNullOrEmpty(currentUserId))
                {
                    currentUserId = User.Identity.GetUserId();
                }
                if (string.IsNullOrEmpty(currentUserId))
                {
                    currentUserId = subTicket.LastUpdateBy ?? subTicket.CreatedBy ?? "admin";
                }

                var linkUrl = !string.IsNullOrWhiteSpace(url) ? url.Trim() : title.Trim();
                if (!linkUrl.StartsWith("http://", StringComparison.OrdinalIgnoreCase) && 
                    !linkUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase) &&
                    (linkUrl.Contains(".") || linkUrl.Contains("/")))
                {
                    linkUrl = "https://" + linkUrl;
                }

                subTicket.Title = title.Trim();
                subTicket.Details = linkUrl;
                subTicket.LastUpdateBy = currentUserId;
                subTicket.LastUpdateDate = DateTimeOffset.Now;

                await Context.SaveChangesAsync();

                return Json(new { success = true, subTicketId = subTicket.TicketId });
            }
            catch (DbEntityValidationException ex)
            {
                var errorMessages = ex.EntityValidationErrors
                    .SelectMany(x => x.ValidationErrors)
                    .Select(x => $"{x.PropertyName}: {x.ErrorMessage}");
                return Json(new { success = false, message = string.Join("; ", errorMessages) });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpPost]
        [Route("ticket-remove-link")]
        [OverrideAuthorization]
        [Authorize]
        public async Task<ActionResult> RemoveLink(int subTicketId)
        {
            var subTicket = await Context.Tickets.FindAsync(subTicketId);
            if (subTicket != null)
            {
                Context.Tickets.Remove(subTicket);
                await Context.SaveChangesAsync();
                return Json(new { success = true });
            }
            return Json(new { success = false, message = "Link not found." });
        }

        [Route("ticket-events")]
        [OverrideAuthorization]
        [Authorize]
        public ActionResult TicketEvents(int ticketId)
        {
            //WARNING! This is also used as a child action and cannot be made async in MVC 5
            var ticket = Context.Tickets.Find(ticketId);
            return PartialView("_TicketEvents", ticket.TicketEvents);
        }

        [Route("ticket-details")]
        [OverrideAuthorization]
        [Authorize]
        public ActionResult TicketDetails(int ticketId)
        {
            //WARNING! This is also used as a child action and cannot be made async in MVC 5
            var ticket = Context.Tickets.Find(ticketId);
            ViewBag.DisplayProjects = Context.Projects.Any();

            var userId = User.Identity.GetUserId();
            var runs = Context.TaskRuns.Where(r => r.TicketId == ticketId).ToList();
            var activeRun = runs.FirstOrDefault(r => r.Status == "Running");
            ViewBag.IsTaskRunning = activeRun != null;
            ViewBag.IsMyTaskRunning = activeRun != null && activeRun.StartedBy == userId;
            ViewBag.ActiveRun = activeRun;
            ViewBag.HasBeenStarted = runs.Any();

            var lastRun = activeRun ?? runs.OrderByDescending(r => r.StartDateTime).FirstOrDefault();
            ViewBag.LastRun = lastRun;

            double totalSeconds = 0;
            foreach (var run in runs)
            {
                var end = run.StopDateTime ?? DateTime.Now;
                totalSeconds += (end - run.StartDateTime).TotalSeconds;
            }
            var duration = TimeSpan.FromSeconds(totalSeconds);
            string formattedDuration;
            if (duration.TotalDays >= 1)
            {
                var days = (int)duration.TotalDays;
                formattedDuration = days == 1 ? "1 day" : string.Format("{0} days", days);
            }
            else if (duration.TotalHours >= 1)
            {
                var hours = (int)duration.TotalHours;
                formattedDuration = hours == 1 ? "1 hour" : string.Format("{0} hours", hours);
            }
            else if (duration.TotalMinutes >= 1)
            {
                var minutes = (int)duration.TotalMinutes;
                formattedDuration = minutes == 1 ? "1 minute" : string.Format("{0} minutes", minutes);
            }
            else
            {
                var seconds = (int)duration.TotalSeconds;
                formattedDuration = seconds == 1 ? "1 second" : string.Format("{0} seconds", seconds);
            }
            ViewBag.WorkDuration = formattedDuration;

            return PartialView("_TicketDetails", ticket);
        }

        [Route("change-ticket-subscription")]
        [HttpPost]
        [OverrideAuthorization]
        [Authorize]
        public async Task<JsonResult> ChangeTicketSubscription(int ticketId)
        {
            var userId = Context.SecurityProvider.CurrentUserId;
            var ticket = await Context.Tickets.Include(t => t.TicketSubscribers).Include(t => t.TicketEvents.Select(e => e.TicketEventNotifications)).FirstOrDefaultAsync(t => t.TicketId == ticketId);
            var subscriber =
                ticket.TicketSubscribers.FirstOrDefault(s => s.SubscriberId == Context.SecurityProvider.CurrentUserId);
            var isSubscribed = false;
            if (subscriber == null)
            {
                subscriber = new TicketSubscriber
                {
                    SubscriberId = userId,
                };
                ticket.TicketSubscribers.Add(subscriber);
                isSubscribed = true;
            }
            else
            {
                ticket.TicketSubscribers.Remove(subscriber);
            }
            await Context.SaveChangesAsync();
            return new JsonCamelCaseResult { Data = new { IsSubscribed = isSubscribed } };
        }

        [HttpGet]
        [OverrideAuthorization]
        [Authorize]
        public async Task<ActionResult> SubTicketView(int? parentTicketId)
        {
            var parentTicket = await Context.Tickets.FindAsync(parentTicketId);
            if (parentTicket == null)
            {
                return HttpNotFound();
            }

            var currentUserId = User.Identity.GetUserId();

            var model = new Ticket
            {
                ParentTicketId = parentTicket.TicketId,
                ProjectId = parentTicket.ProjectId,
                TicketType = parentTicket.TicketType,
                Category = parentTicket.Category,
                Title = string.Empty,
                Details = string.Empty,
                IsHtml = Context.TicketDeskSettings.ClientSettings.GetDefaultTextEditorType() == "summernote",
                TicketStatus = TicketStatus.Active,
                Owner = currentUserId,
                CreatedBy = currentUserId,
                CurrentStatusSetBy = currentUserId,
                LastUpdateBy = currentUserId,
                AffectsCustomer = true
            };

            ViewBag.CurrentActivity = TicketActivity.SubTicket;
            ViewBag.Activity = TicketActivity.SubTicket;
            ViewBag.IsMultiProject = await Context.Projects.CountAsync() > 1;
            ViewBag.IsEditorDefaultHtml = model.IsHtml;

            return PartialView("_SubTicket", model);
        }

        private async Task SetProjectInfoForModelAsync(Ticket ticket)
        {
            if (ticket.ProjectId == default(int))
            {
                var projects = await Context.Projects.Select(s => s.ProjectId).ToListAsync();
                var isMulti = (projects.Count > 1);
                ViewBag.IsMultiProject = isMulti;

                //set to first project if only one project exists, otherwise use user's selected project
                ticket.ProjectId = (isMulti) ? await Context.UserSettingsManager.GetUserSelectedProjectIdAsync(Context) : projects.FirstOrDefault();
            }
        }

        private async Task<bool> CreateTicketAsync(Ticket ticket, Guid tempId)
        {
            if (!string.IsNullOrEmpty(ticket.TicketType) &&
                (ticket.TicketType.Equals("R&D", StringComparison.OrdinalIgnoreCase) ||
                 ticket.TicketType.Equals("CriticalError", StringComparison.OrdinalIgnoreCase) ||
                 ticket.TicketType.Equals("Critical Error", StringComparison.OrdinalIgnoreCase) ||
                 ticket.TicketType.Equals("MinorError", StringComparison.OrdinalIgnoreCase) ||
                 ticket.TicketType.Equals("Minor Error", StringComparison.OrdinalIgnoreCase) ||
                 ticket.TicketType.Equals("Minior Error", StringComparison.OrdinalIgnoreCase)))
            {
                ticket.ApprovedTask = true;
                ticket.ApprovedDateTime = DateTimeOffset.Now;
            }

            Context.Tickets.Add(ticket);
            await Context.SaveChangesAsync();

            if (tempId != Guid.Empty)
            {
                ticket.CommitPendingAttachments(tempId);

                if (!string.IsNullOrEmpty(ticket.Details))
                {
                    var pendingPath = $"/file/pending/{tempId}/";
                    var permPath = $"/file/{ticket.TicketId}/";
                    ticket.Details = System.Text.RegularExpressions.Regex.Replace(ticket.Details, System.Text.RegularExpressions.Regex.Escape(pendingPath), permPath, System.Text.RegularExpressions.RegexOptions.IgnoreCase);

                    var mediaPendingPath = $"/file/media/pending/{tempId}/";
                    var mediaPermPath = $"/file/media/{ticket.TicketId}/";
                    ticket.Details = System.Text.RegularExpressions.Regex.Replace(ticket.Details, System.Text.RegularExpressions.Regex.Escape(mediaPendingPath), mediaPermPath, System.Text.RegularExpressions.RegexOptions.IgnoreCase);

                    await Context.SaveChangesAsync();
                }
            }

            return ticket.TicketId != default(int);
        }

        [HttpGet]
        [Route("get-assigned-to-for-project")]
        [AllowAnonymous]
        public JsonResult GetAssignedToForProject(int projectId)
        {
            var tempTicket = new Ticket { ProjectId = projectId };
            var list = tempTicket.GetAssignedToList(includeEmptyText: true);

            var userIds = list.Where(i => !string.IsNullOrEmpty(i.Value)).Select(i => i.Value).ToList();
            var userManager = DependencyResolver.Current.GetService<TicketDeskUserManager>();
            var userDesigMap = userManager.Users
                .Where(u => userIds.Contains(u.Id))
                .Select(u => new { u.Id, u.DesignationName })
                .ToDictionary(u => u.Id, u => u.DesignationName ?? "");

            var result = list.Cast<System.Web.Mvc.SelectListItem>()
                .Select(i => new
                {
                    value = i.Value,
                    text = i.Text,
                    designation = (!string.IsNullOrEmpty(i.Value) && userDesigMap.ContainsKey(i.Value))
                        ? userDesigMap[i.Value]
                        : ""
                })
                .ToList();

            return Json(result, JsonRequestBehavior.AllowGet);
        }

        [HttpGet]
        [AllowAnonymous]
        [OverrideAuthorization]
        public JsonResult GetTicketList(int selectedProjectId)
        {
            try
            {
                var result = Context.Tickets
                    .Where(n => n.ProjectId == selectedProjectId)
                    .Select(n => new
                    {
                        id = n.TicketId,
                        text = n.Title
                    })
                    .ToList();
                return Json(result, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                Response.StatusCode = 500;
                return Json(new { error = ex.Message }, JsonRequestBehavior.AllowGet);
            }
        }

        [HttpGet]
        [AllowAnonymous]
        [OverrideAuthorization]
        public JsonResult GetModuleList(int selectedProjectId)
        {
            try
            {
                var result = Context.MstModules
                    .Where(n => n.ProjectID == selectedProjectId)
                    .Select(n => new
                    {
                        id = n.ID,
                        text = n.Name
                    }).ToList();

                return Json(result, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                Response.StatusCode = 500;
                return Json(new { error = ex.Message }, JsonRequestBehavior.AllowGet);
            }
        }

        [HttpPost]
        [Route("start-task")]
        [OverrideAuthorization]
        [Authorize]
        public async Task<JsonResult> StartTask(int ticketId, decimal? estimatedDuration = null)
        {
            try
            {
                var userId = User.Identity.GetUserId();
                if (string.IsNullOrEmpty(userId))
                {
                    return Json(new { success = false, message = "User not authenticated" });
                }

                var ticket = await Context.Tickets.FindAsync(ticketId);
                if (ticket == null)
                {
                    return Json(new { success = false, message = "Ticket not found." });
                }

                if (!ticket.ApprovedTask || !ticket.ApprovedDateTime.HasValue)
                {
                    return Json(new { success = false, message = "Task cannot be started because it is not approved." });
                }

                // If estimated duration is provided, validate and update ticket's EstimatedDuration
                if (estimatedDuration.HasValue)
                {
                    if (estimatedDuration.Value <= 0)
                    {
                        return Json(new { success = false, message = "Estimated duration must be greater than 0." });
                    }
                    if (estimatedDuration.Value > 50)
                    {
                        return Json(new { success = false, message = "Estimated duration cannot exceed 50 hours." });
                    }

                    ticket.EstimatedDuration = estimatedDuration.Value;
                    await Context.SaveChangesAsync();
                }
                else if (!ticket.EstimatedDuration.HasValue || ticket.EstimatedDuration.Value <= 0)
                {
                    return Json(new { success = false, requireEstimate = true, message = "Estimation duration is required before starting the task." });
                }

                var now = DateTime.Now;

                // 1. Single Task Rule: Check if user already has an active running task anywhere
                var activeTasks = await Context.TaskRuns
                    .Where(r => r.StartedBy == userId && r.Status == "Running")
                    .ToListAsync();

                foreach (var runningTask in activeTasks)
                {
                    if (runningTask.TicketId == ticketId)
                    {
                        return Json(new { success = false, message = "Task is already running for this ticket." });
                    }

                    // Auto stop already running task with remark "Switched to #ticketid"
                    runningTask.StopDateTime = now;
                    runningTask.Status = "Stopped";
                    runningTask.StopRemark = $"Switched to #{ticketId}";
                    runningTask.StoppedBy = userId;
                }

                // 2. Start new task run FIRST
                var newRun = new TaskRun
                {
                    TicketId = ticketId,
                    StartDateTime = now,
                    Status = "Running",
                    StartedBy = userId,
                    CreatedDate = now
                };
                Context.TaskRuns.Add(newRun);
                await Context.SaveChangesAsync();

                // 3. Recalculate idle time and summary with the new task included
                await CalculateAndRecordIdleTimeAsync(userId, now);

                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpPost]
        [Route("update-approx-date")]
        [OverrideAuthorization]
        [Authorize]
        public async Task<JsonResult> UpdateApproxDate(int ticketId, string approxDate)
        {
            try
            {
                var ticket = await Context.Tickets.FindAsync(ticketId);
                if (ticket == null)
                {
                    return Json(new { success = false, message = "Ticket not found." });
                }

                if (ticket.DueDate.HasValue)
                {
                    return Json(new { success = false, message = "Approx Date is already set and cannot be changed." });
                }

                if (string.IsNullOrWhiteSpace(approxDate))
                {
                    return Json(new { success = false, message = "Please select an Approx Date." });
                }

                DateTime parsedDate;
                string[] formats = new[] { "dd/MM/yyyy", "d/M/yyyy", "MM/dd/yyyy", "M/d/yyyy", "yyyy-MM-dd", "dd-MM-yyyy" };
                bool isParsed = DateTime.TryParseExact(approxDate.Trim(), formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out parsedDate)
                                || DateTime.TryParse(approxDate.Trim(), out parsedDate);

                if (!isParsed)
                {
                    return Json(new { success = false, message = "Invalid date format." });
                }

                ticket.DueDate = new DateTimeOffset(parsedDate.Date);
                await Context.SaveChangesAsync();

                return Json(new { success = true, approxDateFormatted = parsedDate.ToString("MMM dd, yyyy") });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpPost]
        [Route("stop-task")]
        [OverrideAuthorization]
        [Authorize]
        public async Task<JsonResult> StopTask(int ticketId, string remark)
        {
            try
            {
                var userId = User.Identity.GetUserId();
                if (string.IsNullOrEmpty(userId))
                {
                    return Json(new { success = false, message = "User not authenticated" });
                }

                if (string.IsNullOrWhiteSpace(remark))
                {
                    return Json(new { success = false, message = "Remark is compulsory to stop the task." });
                }

                var runningRun = await Context.TaskRuns
                    .FirstOrDefaultAsync(r => r.TicketId == ticketId && r.StartedBy == userId && r.Status == "Running");

                if (runningRun == null)
                {
                    // Check if there is ANY running task on this ticket (e.g. started by previous user before takeover/reassignment)
                    runningRun = await Context.TaskRuns
                        .FirstOrDefaultAsync(r => r.TicketId == ticketId && r.Status == "Running");
                }

                if (runningRun == null)
                {
                    // If no running task for this ticket, look if user has *any* running task anywhere they are trying to stop from here
                    runningRun = await Context.TaskRuns
                        .FirstOrDefaultAsync(r => r.StartedBy == userId && r.Status == "Running");
                }

                if (runningRun == null)
                {
                    return Json(new { success = false, message = "No running task found to stop." });
                }

                var now = DateTime.Now;
                var taskOwnerId = runningRun.StartedBy;

                runningRun.StopDateTime = now;
                runningRun.Status = "Stopped";
                runningRun.StopRemark = remark;
                runningRun.StoppedBy = userId;

                await Context.SaveChangesAsync();

                // Recalculate summary after stopping for task owner and current user
                await CalculateAndRecordIdleTimeAsync(taskOwnerId, now);
                if (taskOwnerId != userId)
                {
                    await CalculateAndRecordIdleTimeAsync(userId, now);
                }

                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        private async Task CalculateAndRecordIdleTimeAsync(string userId, DateTime currentTimestamp)
        {
            var today = currentTimestamp.Date;
            var workStartTime = today.AddHours(9);  // 09:00 AM
            var workEndTime = today.AddHours(18);   // 06:00 PM

            if (currentTimestamp <= workStartTime)
            {
                return;
            }

            var limitTimestamp = currentTimestamp > workEndTime ? workEndTime : currentTimestamp;

            // Load all task runs for today by this user
            var todayTaskRuns = await Context.TaskRuns
                .Where(r => r.StartedBy == userId && DbFunctions.TruncateTime(r.StartDateTime) == today)
                .OrderBy(r => r.StartDateTime)
                .ToListAsync();

            // Remove existing idle logs for today for this user to ensure clean, non-overlapping recalculation
            var existingLogsToday = await Context.UserIdleLogs
                .Where(l => l.UserId == userId && DbFunctions.TruncateTime(l.LogDate) == today)
                .ToListAsync();

            if (existingLogsToday.Any())
            {
                Context.UserIdleLogs.RemoveRange(existingLogsToday);
            }

            // Calculate gaps between workStartTime (09:00 AM) and limitTimestamp
            DateTime cursor = workStartTime;

            foreach (var run in todayTaskRuns)
            {
                var runStartRaw = run.StartDateTime.Kind == DateTimeKind.Utc ? run.StartDateTime.ToLocalTime() : run.StartDateTime;
                var runStart = runStartRaw < workStartTime ? workStartTime : runStartRaw;
                if (runStart > limitTimestamp) runStart = limitTimestamp;

                if (runStart > cursor)
                {
                    // There is an idle gap between cursor and runStart
                    DateTime gapStart = cursor;
                    DateTime gapEnd = runStart;
                    int gapMins = (int)(gapEnd - gapStart).TotalMinutes;

                    if (gapMins > 0)
                    {
                        Context.UserIdleLogs.Add(new UserIdleLog
                        {
                            UserId = userId,
                            IdleStartDate = gapStart,
                            IdleEndDate = gapEnd,
                            IdleMinutes = gapMins,
                            LogDate = today,
                            CreatedDate = DateTime.Now
                        });
                    }
                }

                DateTime? runEndRaw = run.StopDateTime.HasValue ? (run.StopDateTime.Value.Kind == DateTimeKind.Utc ? run.StopDateTime.Value.ToLocalTime() : run.StopDateTime.Value) : (DateTime?)null;
                var runEnd = (runEndRaw ?? limitTimestamp);
                if (runEnd > limitTimestamp) runEnd = limitTimestamp;

                if (runEnd > cursor)
                {
                    cursor = runEnd;
                }
            }

            // After checking all tasks, if cursor is still before limitTimestamp, log remaining gap
            if (cursor < limitTimestamp)
            {
                DateTime gapStart = cursor;
                DateTime gapEnd = limitTimestamp;
                int gapMins = (int)(gapEnd - gapStart).TotalMinutes;

                if (gapMins > 0)
                {
                    Context.UserIdleLogs.Add(new UserIdleLog
                    {
                        UserId = userId,
                        IdleStartDate = gapStart,
                        IdleEndDate = gapEnd,
                        IdleMinutes = gapMins,
                        LogDate = today,
                        CreatedDate = DateTime.Now
                    });
                }
            }

            // Save log changes to DB so summary can compute accurately
            await Context.SaveChangesAsync();

            // Calculate total idle & task minutes from all records today
            var allIdleLogsToday = await Context.UserIdleLogs
                .Where(l => l.UserId == userId && DbFunctions.TruncateTime(l.LogDate) == today)
                .ToListAsync();

            int totalIdleMins = allIdleLogsToday.Sum(l => l.IdleMinutes);

            double totalTaskSecs = 0;
            foreach (var run in todayTaskRuns)
            {
                var runStartRaw = run.StartDateTime.Kind == DateTimeKind.Utc ? run.StartDateTime.ToLocalTime() : run.StartDateTime;
                var start = runStartRaw < workStartTime ? workStartTime : runStartRaw;

                DateTime? runEndRaw = run.StopDateTime.HasValue ? (run.StopDateTime.Value.Kind == DateTimeKind.Utc ? run.StopDateTime.Value.ToLocalTime() : run.StopDateTime.Value) : (DateTime?)null;
                var end = (runEndRaw ?? limitTimestamp);
                if (end > limitTimestamp) end = limitTimestamp;
                if (end > start)
                {
                    totalTaskSecs += (end - start).TotalSeconds;
                }
            }

            int totalTaskMins = (int)(totalTaskSecs / 60);

            var summary = await Context.UserIdleSummaries
                .FirstOrDefaultAsync(s => s.UserId == userId && DbFunctions.TruncateTime(s.SummaryDate) == today);

            if (summary == null)
            {
                summary = new UserIdleSummary
                {
                    UserId = userId,
                    SummaryDate = today,
                    TotalWorkingMinutes = 540,
                    TotalTaskMinutes = totalTaskMins,
                    TotalIdleMinutes = totalIdleMins,
                    LastUpdated = DateTime.Now
                };
                Context.UserIdleSummaries.Add(summary);
            }
            else
            {
                summary.TotalIdleMinutes = totalIdleMins;
                summary.TotalTaskMinutes = totalTaskMins;
                summary.LastUpdated = DateTime.Now;
            }

            await Context.SaveChangesAsync();
        }
    }
}