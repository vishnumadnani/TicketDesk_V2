using ClosedXML.Excel;
using log4net;
using Microsoft.AspNet.Identity;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Web.Mvc;
using TicketDesk.Domain;
using TicketDesk.Domain.Model;
using TicketDesk.Domain.Model.ViewModel;
using TicketDesk.Web.Client.Infrastructure.Filters;
using TicketDesk.Web.Client.Models;
using TicketDesk.Web.Identity;

namespace TicketDesk.Web.Client.Controllers
{
    [RoutePrefix("tickets")]
    [Route("{action=index}")]
    public class TicketCenterController : Controller
    {
        private TdDomainContext Context { get; set; }
        private static readonly ILog log = LogManager.GetLogger("ErrorAppender");

        public TicketCenterController(TdDomainContext context)
        {
            Context = context;
        }

        [VgAuthorization]
        [Route("reset-user-lists")]
        public async Task<ActionResult> ResetUserLists()
        {
            var uId = Context.SecurityProvider.CurrentUserId;
            await Context.UserSettingsManager.ResetAllListSettingsForUserAsync(uId);
            var x = await Context.SaveChangesAsync();
            return RedirectToAction("Index");
        }

        [VgAuthorization]
        // GET: TicketCenter
        [Route("{listName?}/{page:int?}")]
        public async Task<ActionResult> Index(int? page, string listName)
        {
            var pageNumber = page ?? 1;
            var userId = Context.SecurityProvider.CurrentUserId;
            var userSettings = await Context.UserSettingsManager.GetSettingsForUserAsync(userId);
            bool settingsChanged = false;
            foreach (var ls in userSettings.ListSettings)
            {
                if (ls.ItemsPerPage <= 0)
                {
                    ls.ItemsPerPage = 12;
                    settingsChanged = true;
                }
            }
            if (settingsChanged)
            {
                await Context.SaveChangesAsync();
            }

            IEnumerable<UserTicketListSetting> listMenuModel = userSettings.ListSettings;
            var tdAccountManager = DependencyResolver.Current.GetService<TicketDeskAccountManager>();
            var userSettingsListSettings = userSettings.ListSettings
                     .Where(x => x.ListName == "livetickets"
                                 ? tdAccountManager.HasPermission(userId, "TicketActivity", "Live", true)
                                 : (x.ListName == "holdtickets" || tdAccountManager.HasPermission(userId, "tickets", x.ListName, true)))
                     .ToList();

            var firstAllowedList = userSettingsListSettings.FirstOrDefault()?.ListName;

            if (string.IsNullOrWhiteSpace(listName) || string.Equals(listName, "all", StringComparison.OrdinalIgnoreCase))
            {
                listName = firstAllowedList ?? "unassigned";
            }
            // TODO: Added By Vishnu 29-10-2026 - Prevent treating 'reports' as a ticket list; redirect to Reports page
            else if (string.Equals(listName, "reports", StringComparison.OrdinalIgnoreCase))
            {
                // 'reports' is a separate controller/feature, redirect to proper Reports page
                return RedirectToAction("Index", "Reports");
            }
            else if (userSettingsListSettings.Any() && !userSettingsListSettings.Any(x => string.Equals(x.ListName, listName, StringComparison.OrdinalIgnoreCase)))
            {
                if (Request.IsAjaxRequest())
                {
                    listName = firstAllowedList ?? "unassigned";
                }
                else
                {
                    return RedirectToAction("Index", new { listName = firstAllowedList ?? "unassigned" });
                }
            }

            if (SanitizeListSettings(userSettings, userId))
            {
                await SaveUserSettingsDirectAsync(userSettings);
            }

            if (listName == "unassigned" || listName == "assignedToMe" || listName == "mytickets")
            {
                var targetList = userSettingsListSettings.FirstOrDefault(x => x.ListName == listName);
                if (targetList != null)
                {
                    var statusFilter = targetList.FilterColumns.FirstOrDefault(fc => fc.ColumnName == "TicketStatus");
                    if (statusFilter != null && (statusFilter.UseEqualityComparison == false || (statusFilter.ColumnValue != null && statusFilter.ColumnValue.ToString() == "Closed")))
                    {
                        targetList.FilterColumns.Remove(statusFilter);
                        await SaveUserSettingsDirectAsync(userSettings);
                    }
                }
            }

            if (listName == "livetickets")
            {
                var liveList = userSettingsListSettings.FirstOrDefault(x => x.ListName == "livetickets");
                if (liveList != null)
                {
                    var todayStr = DateTime.Today.ToString("yyyy-MM-dd");
                    var todayRange = string.Format("{0} - {1}", todayStr, todayStr);
                    var fColumn = liveList.FilterColumns.FirstOrDefault(fc => fc.ColumnName == "LiveDateRange");
                    if (fColumn == null)
                    {
                        fColumn = new UserTicketListFilterColumn("LiveDateRange")
                        {
                            ColumnValueType = typeof(string),
                            UseEqualityComparison = true,
                            ColumnValue = todayRange
                        };
                        liveList.FilterColumns.Add(fColumn);
                    }
                    else
                    {
                        fColumn.ColumnValue = todayRange;
                    }
                    await SaveUserSettingsDirectAsync(userSettings);
                }
            }

            ViewBag.FromList = listName;
            var viewModel = await TicketCenterListViewModel.GetViewModelAsync(pageNumber, listName, Context, Context.SecurityProvider.CurrentUserId);//new TicketCenterListViewModel(listName, model, Context, User.Identity.GetUserId());

            var runningTicketIds = await Context.TaskRuns
                .Where(r => r.Status == "Running")
                .Select(r => r.TicketId)
                .ToListAsync();
            ViewBag.UserRunningTicketIds = runningTicketIds;

            var userTaskRuns = await Context.TaskRuns
                .Select(r => new { r.TicketId, r.Status })
                .ToListAsync();
            var userTaskStatuses = userTaskRuns
                .GroupBy(r => r.TicketId)
                .Select(g => new
                {
                    TicketId = g.Key,
                    IsRunning = g.Any(r => r.Status == "Running")
                })
                .ToDictionary(x => x.TicketId, x => x.IsRunning ? "Running" : "Stopped");
            ViewBag.UserTaskStatuses = userTaskStatuses;
            ViewBag.FromList = listName;

            if (Request.IsAjaxRequest())
            {
                return PartialView("_TicketList", viewModel);
            }
            return View(viewModel);
        }

        [VgAuthorization]
        [Route("pageList/{listName=mytickets}/{page:int?}")]
        public async Task<ActionResult> PageList(int? page, string listName, bool? isTaskRunning = null)
        {
            return await GetTicketListPartial(page, listName, isTaskRunning);
        }

        [HttpPost]
        [VgAuthorization]
        [Route("updatePageSize/{listName=opentickets}/{pageSize:int}")]
        public async Task<ActionResult> UpdatePageSize(string listName, int pageSize)
        {
            if (pageSize <= 0)
            {
                return Json(new { success = false, message = "Invalid page size" });
            }

            var uId = Context.SecurityProvider.CurrentUserId;
            var userSetting = await Context.UserSettingsManager.GetSettingsForUserAsync(uId);

            var activeListSetting = userSetting.GetUserListSettingByName(listName)
                                    ?? userSetting.GetUserListSettingByName("opentickets")
                                    ?? userSetting.ListSettings.FirstOrDefault();

            if (activeListSetting != null)
            {
                activeListSetting.ItemsPerPage = pageSize;
                var json = Newtonsoft.Json.JsonConvert.SerializeObject(userSetting.ListSettings);
                await Context.Database.ExecuteSqlCommandAsync(
                    "UPDATE dbo.UserSettings SET ListSettingsJson = @p0 WHERE UserId = @p1",
                    json, uId);
                return Json(new { success = true, listName = activeListSetting.ListName, pageSize = pageSize });
            }

            return Json(new { success = false, message = "Tab list setting not found" });
        }

        [VgAuthorization]
        [Route("filterList/{listName=opentickets}/{page:int?}")]
        public async Task<ActionResult> FilterList(
            string listName,
            int pageSize,
            string ticketStatus,
            string priority,
            string owner,
            string assignedTo,
            string category,
            string liveDateRange = null,
            bool? isTaskRunning = null
            )
        {
            var uId = Context.SecurityProvider.CurrentUserId;
            var userSetting = await Context.UserSettingsManager.GetSettingsForUserAsync(uId);

            var activeListSetting = userSetting.GetUserListSettingByName(listName)
                                    ?? userSetting.GetUserListSettingByName("opentickets")
                                    ?? userSetting.ListSettings.FirstOrDefault();

            if (activeListSetting != null && pageSize > 0)
            {
                activeListSetting.ItemsPerPage = pageSize;
            }

            foreach (var listSetting in userSetting.ListSettings)
            {
                var dateRangeForTab = (listSetting.ListName == "livetickets") ? liveDateRange : null;
                var listPageSize = (listSetting == activeListSetting && pageSize > 0) ? pageSize : listSetting.ItemsPerPage;
                listSetting.ModifyFilterSettings(listPageSize, ticketStatus, owner, assignedTo, category, priority, dateRangeForTab);
            }

            SanitizeListSettings(userSetting, uId);

            await SaveUserSettingsDirectAsync(userSetting);

            if (Request.IsAjaxRequest())
            {
                return await GetTicketListPartial(null, listName, isTaskRunning);
            }
            return RedirectToAction("Index", new { listName = listName });
        }

        [VgAuthorization]
        [Route("sortList/{listName=opentickets}/{page:int?}")]
        public async Task<PartialViewResult> SortList(
            int? page,
            string listName,
            string columnName,
            bool isMultiSort = false)
        {
            var uId = Context.SecurityProvider.CurrentUserId;
            var userSetting = await Context.UserSettingsManager.GetSettingsForUserAsync(uId);
            var currentListSetting = userSetting.GetUserListSettingByName(listName)
                                     ?? userSetting.GetUserListSettingByName("opentickets")
                                     ?? userSetting.ListSettings.FirstOrDefault();

            var sortCol = currentListSetting != null ? currentListSetting.SortColumns.SingleOrDefault(sc => sc.ColumnName == columnName) : null;

            if (isMultiSort)
            {
                if (sortCol != null)// column already in sort, remove from sort
                {
                    if (currentListSetting.SortColumns.Count > 1)//only remove if there are more than one sort
                    {
                        currentListSetting.SortColumns.Remove(sortCol);
                    }
                }
                else// column not in sort, add to sort
                {
                    currentListSetting.SortColumns.Add(new UserTicketListSortColumn(columnName, ColumnSortDirection.Ascending));
                }
            }
            else
            {
                // TODO: Added By Vishnu 30-10-2026 - Clean single-column ASC/DESC toggle without legacy multi-column interference
                if (sortCol != null)
                {
                    var newDir = (sortCol.SortDirection == ColumnSortDirection.Ascending) ? ColumnSortDirection.Descending : ColumnSortDirection.Ascending;
                    currentListSetting.SortColumns.Clear();
                    currentListSetting.SortColumns.Add(new UserTicketListSortColumn(columnName, newDir));
                }
                else
                {
                    currentListSetting.SortColumns.Clear();
                    currentListSetting.SortColumns.Add(new UserTicketListSortColumn(columnName, ColumnSortDirection.Ascending));
                }
            }

            await SaveUserSettingsDirectAsync(userSetting);

            return await GetTicketListPartial(page, listName);
        }

        [HttpPost]
        [Route("SetUserSelectedProjects")]
        public async Task<ActionResult> SetUserSelectedProjects(string projectIds)
        {
            var userId = Context.SecurityProvider.CurrentUserId;
            if (string.IsNullOrEmpty(userId) && User.Identity.IsAuthenticated)
            {
                userId = Microsoft.AspNet.Identity.IdentityExtensions.GetUserId(User.Identity);
            }

            await Context.UserSettingsManager.UpdateUserSelectedProjectIdsAsync(projectIds, userId);
            try
            {
                await Context.SaveChangesAsync();
            }
            catch { }

            return Json(new { success = true });
        }

        private async Task SaveUserSettingsDirectAsync(UserSetting userSetting)
        {
            if (userSetting != null && !string.IsNullOrEmpty(userSetting.UserId) && userSetting.ListSettings != null)
            {
                var json = Newtonsoft.Json.JsonConvert.SerializeObject(userSetting.ListSettings);
                await Context.Database.ExecuteSqlCommandAsync(
                    "UPDATE dbo.UserSettings SET ListSettingsJson = @p0 WHERE UserId = @p1",
                    json, userSetting.UserId);
            }
        }

        private async Task<PartialViewResult> GetTicketListPartial(int? page, string listName, bool? isTaskRunning = null)
        {
            var pageNumber = page ?? 1;
            var userId = Context.SecurityProvider.CurrentUserId;
            //var t  = TicketCenterListViewModel
            var viewModel = await TicketCenterListViewModel.GetViewModelAsync(pageNumber, listName, Context, userId, isTaskRunning);

            var runningTicketIds = await Context.TaskRuns
                .Where(r => r.Status == "Running")
                .Select(r => r.TicketId)
                .ToListAsync();
            ViewBag.UserRunningTicketIds = runningTicketIds;

            var userTaskRuns = await Context.TaskRuns
                .Select(r => new { r.TicketId, r.Status })
                .ToListAsync();
            var userTaskStatuses = userTaskRuns
                .GroupBy(r => r.TicketId)
                .Select(g => new
                {
                    TicketId = g.Key,
                    IsRunning = g.Any(r => r.Status == "Running")
                })
                .ToDictionary(x => x.TicketId, x => x.IsRunning ? "Running" : "Stopped");
            ViewBag.UserTaskStatuses = userTaskStatuses;
            ViewBag.FromList = listName;

            return PartialView("_TicketList", viewModel);
        }

        [Authorize]
        [OverrideAuthorization]
        [HttpGet]
        [Route("quick-details")]
        public async Task<ActionResult> QuickDetails(int id, string FromList = "")
        {
            var ticket = await Context.Tickets
                .Include(t => t.Project)
                .Include(t => t.TicketSubscribers)
                .Include(t => t.TicketEvents)
                .FirstOrDefaultAsync(t => t.TicketId == id);

            if (ticket == null)
            {
                return HttpNotFound();
            }

            if (ticket.ModuleID.HasValue)
            {
                var module = await Context.MstModules.FirstOrDefaultAsync(m => m.ID == ticket.ModuleID.Value);
                ViewBag.ModuleName = module != null ? module.Name : null;
            }

            var runs = await Context.TaskRuns.Where(r => r.TicketId == id).ToListAsync();
            bool isTaskRunning = runs.Any(r => r.Status == "Running");
            ViewBag.TaskStatus = runs.Any() ? (isTaskRunning ? "Running" : "Stopped") : null;

            if (runs.Any())
            {
                double totalSeconds = 0;
                foreach (var run in runs)
                {
                    var end = run.StopDateTime ?? DateTime.Now;
                    totalSeconds += (end - run.StartDateTime).TotalSeconds;
                }
                if (totalSeconds < 0) { totalSeconds = 0; }

                string formattedTotalStr = "";
                if (totalSeconds > 0)
                {
                    var ts = TimeSpan.FromSeconds(totalSeconds);
                    var parts = new List<string>();
                    if ((int)ts.TotalHours > 0)
                    {
                        parts.Add(string.Format("{0} {1}", (int)ts.TotalHours, (int)ts.TotalHours == 1 ? "hr" : "hrs"));
                    }
                    if (ts.Minutes > 0)
                    {
                        parts.Add(string.Format("{0} {1}", ts.Minutes, ts.Minutes == 1 ? "minute" : "minutes"));
                    }
                    if (ts.Seconds > 0 && (int)ts.TotalHours == 0 && ts.Minutes == 0)
                    {
                        parts.Add(string.Format("{0} {1}", ts.Seconds, ts.Seconds == 1 ? "second" : "seconds"));
                    }
                    formattedTotalStr = string.Join(" ", parts);
                    if (string.IsNullOrEmpty(formattedTotalStr))
                    {
                        formattedTotalStr = "0 seconds";
                    }
                }
                else
                {
                    formattedTotalStr = "0 seconds";
                }
                ViewBag.WorkDuration = formattedTotalStr;
            }
            else
            {
                ViewBag.WorkDuration = "-";
            }

            var userId = Context.SecurityProvider.CurrentUserId;
            var activeRun = runs.FirstOrDefault(r => r.Status == "Running");
            ViewBag.IsTaskRunning = activeRun != null;
            ViewBag.IsMyTaskRunning = activeRun != null && activeRun.StartedBy == userId;
            ViewBag.ActiveRun = activeRun;
            ViewBag.HasBeenStarted = runs.Any();
            ViewBag.LastRun = activeRun ?? runs.OrderByDescending(r => r.StartDateTime).FirstOrDefault();
            ViewBag.CurrentUserId = userId;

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
                        FromList = segs[tIdx + 1];
                    }
                }
            }
            ViewBag.FromList = !string.IsNullOrEmpty(FromList) ? FromList : "opentickets";
            return PartialView("_TicketQuickDrawer", ticket);
        }

        [Authorize]
        [OverrideAuthorization]
        [HttpPost]
        [Route("add-quick-comment")]
        public async Task<JsonResult> AddQuickComment(int ticketId, string comment)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(comment))
                {
                    return Json(new { success = false, message = "Comment cannot be empty." });
                }

                var ticket = await Context.Tickets.FindAsync(ticketId);
                if (ticket == null)
                {
                    return Json(new { success = false, message = "Ticket not found." });
                }

                var activityFn = Context.TicketActions.AddComment(comment);
                ticket.PerformAction(activityFn);
                await Context.SaveChangesAsync();

                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        //TODO: Added By Vishnu 17-07-2026
        [VgAuthorization]
        [HttpGet]
        [Route("ticket-subtasks/{id:int}")]
        public async Task<ActionResult> SubTasks(int id)
        {
            var subTasks = await Context.Tickets
                .Where(t => t.ParentTicketId == id)
                .OrderByDescending(t => t.CreatedDate)
                .ToListAsync();

            ViewBag.ParentTicketId = id;

            // Existing AssignedTo lookup...
            var userManager = DependencyResolver.Current.GetService<TicketDeskUserManager>();
            var userIds = subTasks.Where(t => !string.IsNullOrEmpty(t.AssignedTo)).Select(t => t.AssignedTo).Distinct().ToList();
            var displayNames = new Dictionary<string, string>();
            foreach (var userId in userIds)
            {
                var user = userManager.FindById(userId);
                displayNames[userId] = user?.DisplayName ?? userId;
            }
            ViewBag.AssignedDisplayNames = displayNames;

            // NEW: ProjectId -> ProjectName lookup
            var projectIds = subTasks.Select(t => t.ProjectId).Distinct().ToList();
            var projectNames = await Context.Projects
                .Where(p => projectIds.Contains(p.ProjectId))
                .ToDictionaryAsync(p => p.ProjectId, p => p.ProjectName); // adjust property names if different
            ViewBag.ProjectNames = projectNames;

            return View("_TicketSubTasks", subTasks);
        }

        [VgAuthorization]
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Route("sub-ticket")]
        public async Task<ActionResult> SubTicket(
        int ticketId,
        string title,
        string details,
        string ticketType,
        string category,
        bool affectsCustomer,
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
                ProjectId = parentTicket.ProjectId,
                Title = title,
                Details = details.StripHtmlWhenEmpty(),
                TicketType = ticketType,
                Category = category,
                AffectsCustomer = affectsCustomer,
                TicketStatus = TicketStatus.Active,
                CreatedBy = currentUserId,
                CreatedDate = DateTimeOffset.Now,
                Owner = currentUserId,
                LastUpdateBy = currentUserId,
                LastUpdateDate = DateTimeOffset.Now,
                CurrentStatusSetBy = currentUserId,
                CurrentStatusDate = DateTimeOffset.Now
            };

            Context.Tickets.Add(subTicket);

            subTicket.TicketEvents.Add(
                TicketEvent.CreateActivityEvent(currentUserId, TicketActivity.Create, comment, null, null));

            parentTicket.TicketEvents.Add(
                TicketEvent.CreateActivityEvent(currentUserId, TicketActivity.SubTicket, comment, null, null));

            await Context.SaveChangesAsync();

            return RedirectToAction("Details", "Ticket", new { id = subTicket.TicketId });
        }

        //TODO: Added By Vishnu 01-08-2026 to 05-08-2026 [ Export from collection of objects to Excel]
        [HttpGet]
        [Route("~/TicketCenter/ExportTickets")]
        [AllowAnonymous]
        public async Task<ActionResult> ExportTickets(string listName, string projectName)
        {
            listName = listName ?? "";

            var userId = Context.SecurityProvider?.CurrentUserId;
            if (string.IsNullOrWhiteSpace(userId) && User.Identity != null && User.Identity.IsAuthenticated)
            {
                userId = Microsoft.AspNet.Identity.IdentityExtensions.GetUserId(User.Identity);
            }

            var userSettings = await Context.UserSettingsManager.GetSettingsForUserAsync(userId);
            var currentList = userSettings?.GetUserListSettingByName(listName) ?? new UserTicketListSetting(listName, listName, 0, true);

            var filterCols = new List<FilterColumn>();

            if (string.Equals(listName, "unassigned", StringComparison.OrdinalIgnoreCase))
            {
                filterCols.Add(new FilterColumn { ColumnName = "TicketStatus", Operator = "!=", ColumnValue = "Closed" });
                filterCols.Add(new FilterColumn { ColumnName = "AssignedTo", Operator = "=", ColumnValue = "" });
            }
            else if (string.Equals(listName, "assignedtome", StringComparison.OrdinalIgnoreCase))
            {
                filterCols.Add(new FilterColumn { ColumnName = "TicketStatus", Operator = "!=", ColumnValue = "Closed" });
                filterCols.Add(new FilterColumn { ColumnName = "AssignedTo", Operator = "=", ColumnValue = userId });
            }
            else if (string.Equals(listName, "mytickets", StringComparison.OrdinalIgnoreCase))
            {
                filterCols.Add(new FilterColumn { ColumnName = "TicketStatus", Operator = "!=", ColumnValue = "Closed" });
                filterCols.Add(new FilterColumn { ColumnName = "Owner", Operator = "=", ColumnValue = userId });
            }
            else if (string.Equals(listName, "opentickets", StringComparison.OrdinalIgnoreCase))
            {
                filterCols.Add(new FilterColumn { ColumnName = "TicketStatus", Operator = "!=", ColumnValue = "Closed" });
            }
            else if (string.Equals(listName, "historytickets", StringComparison.OrdinalIgnoreCase))
            {
                filterCols.Add(new FilterColumn { ColumnName = "TicketStatus", Operator = "=", ColumnValue = "Closed" });
            }
            else if (string.Equals(listName, "holdtickets", StringComparison.OrdinalIgnoreCase))
            {
                filterCols.Add(new FilterColumn { ColumnName = "TicketStatus", Operator = "=", ColumnValue = "Hold" });
            }
            else
            {
                filterCols = currentList.FilterColumns
                    .Select(x => new FilterColumn
                    {
                        ColumnName = x.ColumnName,
                        ColumnValue = Convert.ToString(x.ColumnValue),
                        Operator = (x.UseEqualityComparison.HasValue && !x.UseEqualityComparison.Value) ? "!=" : "="
                    })
                    .ToList();
            }

            var sortCols = currentList.SortColumns
                .Select(x => new SortColumn { ColumnName = x.ColumnName, SortDirection = Convert.ToString(x.SortDirection) })
                .ToList();

            var projectId = await Context.UserSettingsManager.GetUserSelectedProjectIdAsync(Context);

            var ticketManager = DependencyResolver.Current.GetService<TicketManager>();
            string projectTitle = "";
            if (projectName == "")
            {
                projectTitle = "All Projects"; // default when no specific project is selected
            }
            else
            {
                projectTitle = projectName;
            }

            if (projectId != default(int))
            {
                var projectNameResult = await ticketManager.GetTicketsAsync(
                    new TicketSearchRequest
                    {
                        UserId = userId,
                        PageNumber = 1,
                        PageSize = 1,
                        FilterColumns = new List<FilterColumn>
                        {
                           new FilterColumn { ColumnName = "Tickets.ProjectId", ColumnValue = Convert.ToString(projectId) }
                        },
                        SortColumns = new List<SortColumn>()
                    },
                    log);

                var sampleTicket = projectNameResult.Items.FirstOrDefault();
                projectTitle = !string.IsNullOrWhiteSpace(sampleTicket?.ProjectName)
                    ? sampleTicket.ProjectName
                    : currentList.ListDisplayName; // fallback only if the project truly has zero tickets ever

                filterCols.Add(new FilterColumn { ColumnName = "Tickets.ProjectId", ColumnValue = Convert.ToString(projectId) });
            }

            var result = await ticketManager.GetExportTickets(
                new TicketSearchRequest
                {
                    UserId = userId,
                    PageNumber = 1,
                    PageSize = 1000000,
                    FilterColumns = filterCols,
                    SortColumns = sortCols,
                    listName = listName
                },
                log);

            var tickets = result.Items.ToList();
            log.Info($"ExportTickets: listName={listName}, userId={userId}, projectId={projectId}, ticketCount={tickets.Count}");

            if (!string.IsNullOrWhiteSpace(projectName)
                      && !string.Equals(projectName, "All Projects", StringComparison.OrdinalIgnoreCase))
            {
                List<string> selectedProjects = projectName
                    .Split(new char[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                    .Select(p => p.Trim())
                    .ToList();

                tickets = tickets
                    .Where(t => selectedProjects.Contains(t.ProjectName, StringComparer.OrdinalIgnoreCase))
                    .ToList();
            }

            using (var workbook = new XLWorkbook())
            {
                var ws = workbook.Worksheets.Add(currentList.ListDisplayName);

                string[] headers =
                {
                    "#", "Task Date", "Task -Person", "Module", "Task Type", "Status", "Task-point",
                    "Devloper Name", "Devloper Task Assign  Dt.", "Tester Task Assign  Dt.",
                    "Aprrox Complited Date", "Actual Comlipted date", "+/- Day's", "Note"
                };

                int lastCol = headers.Length;

                const int rowOffset = 1;
                const int colOffset = 1;

                int titleRow = 1 + rowOffset;
                int headerRow = 2 + rowOffset;
                int firstDataRow = 3 + rowOffset;
                int firstCol = 1 + colOffset;
                int lastColAdj = lastCol + colOffset;

                var projectColors = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                {
                    {"All Projects", "#E2F0D9"},
                    {"Default",      "#E2F0D9"},
                    {"CLV",          "#E2F0D9"},
                    {"MFG",          "#E2F0D9"},
                    {"Inventory",    "#E2F0D9"},
                    {"Pricing",      "#E2F0D9"},
                };

                if (!string.IsNullOrWhiteSpace(projectName)
                && !string.Equals(projectName, "All Projects", StringComparison.OrdinalIgnoreCase))
                {
                    List<string> selectedProjectslist = projectName
                    .Split(new char[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                    .Select(p => p.Trim())
                    .ToList();

                    projectColors = projectColors
                    .Where(t => selectedProjectslist.Contains(t.Key, StringComparer.OrdinalIgnoreCase))
                    .ToDictionary(t => t.Key, t => t.Value, StringComparer.OrdinalIgnoreCase);
                }

                string colorHex = projectColors.TryGetValue(projectTitle, out var hex) ? hex : "#E2F0D9";
                var titleFill = XLColor.FromHtml(colorHex);

                ws.Cell(titleRow, firstCol).Value = DateTime.Today;
                ws.Cell(titleRow, firstCol).Style.NumberFormat.Format = "dd-MM-yyyy";
                ws.Cell(titleRow, firstCol).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                ws.Cell(titleRow, firstCol).Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;

                ws.Range(titleRow, firstCol + 1, titleRow, lastColAdj).Merge();
                ws.Cell(titleRow, firstCol + 1).Value = projectTitle + " Task List :  Project  Point List";
                ws.Cell(titleRow, firstCol + 1).Style.Font.Bold = true;
                ws.Cell(titleRow, firstCol + 1).Style.Font.FontSize = 14;
                ws.Cell(titleRow, firstCol + 1).Style.NumberFormat.Format = "dd/MM/yyyy";
                ws.Cell(titleRow, firstCol + 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                ws.Cell(titleRow, firstCol + 1).Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;

                var row1Range = ws.Range(titleRow, firstCol, titleRow, lastColAdj);
                row1Range.Style.Fill.BackgroundColor = titleFill;
                row1Range.Style.Font.Bold = true;
                ws.Row(titleRow).Height = 22;

                for (int i = 0; i < headers.Length; i++)
                {
                    var cell = ws.Cell(headerRow, firstCol + i);
                    cell.Value = headers[i];
                    cell.Style.Font.Bold = true;
                    cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                    cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
                    cell.Style.Alignment.WrapText = true;
                }

                var headerRange = ws.Range(headerRow, firstCol, headerRow, lastColAdj);
                headerRange.Style.Fill.BackgroundColor = titleFill;
                ws.Row(headerRow).Height = 30;

                int row = firstDataRow;

                bool isAllProjects = string.Equals(projectTitle, "All Projects", StringComparison.OrdinalIgnoreCase)
                                     || (!string.IsNullOrEmpty(projectName) && projectName.Contains(","));

                if (isAllProjects)
                {
                    var projects = await Context.Projects.OrderBy(p => p.ProjectName).ToListAsync();

                    if (!string.IsNullOrWhiteSpace(projectName) && !string.Equals(projectName, "All Projects", StringComparison.OrdinalIgnoreCase))
                    {
                        var selectedProjectNames = projectName
                            .Split(new char[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                            .Select(p => p.Trim())
                            .ToList();

                        projects = projects
                            .Where(p => selectedProjectNames.Contains(p.ProjectName, StringComparer.OrdinalIgnoreCase))
                            .ToList();
                    }

                    var ticketsGrouped = tickets.GroupBy(t => t.ProjectId).ToDictionary(g => g.Key, g => g.ToList());

                    foreach (var p in projects)
                    {
                        // Add Project Header Row (merged, light green background)
                        ws.Range(row, firstCol, row, lastColAdj).Merge();
                        var pCell = ws.Cell(row, firstCol);
                        pCell.Value = p.ProjectName;
                        pCell.Style.Font.Bold = true;
                        pCell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                        pCell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
                        ws.Range(row, firstCol, row, lastColAdj).Style.Fill.BackgroundColor = XLColor.FromHtml("#C6E0B4");
                        ws.Row(row).Height = 20;
                        row++;

                        List<Ticket> projectTickets = ticketsGrouped.TryGetValue(p.ProjectId, out var tList) ? tList : new List<Ticket>();
                        int ticketIndex = 1;

                        foreach (var t in projectTickets)
                        {
                            decimal? estVal = t.EstimatedDuration;
                            decimal? actVal = t.ActualDuration;
                            DateTime baseDate = t.CreatedDate.LocalDateTime;

                            DateTime? estimatedDate = t.DueDate.HasValue ? t.DueDate.Value.DateTime : (estVal.HasValue ? (DateTime?)baseDate.AddDays((double)estVal.Value) : null);
                            DateTime? actualDate = t.ResolutionDate.HasValue ? t.ResolutionDate.Value.DateTime : (actVal.HasValue ? (DateTime?)baseDate.AddDays((double)actVal.Value) : null);

                            ws.Cell(row, firstCol + 0).Value = ticketIndex++;
                            ws.Cell(row, firstCol + 1).Value = t.CreatedDate.DateTime;
                            ws.Cell(row, firstCol + 1).Style.NumberFormat.Format = "dd/MM/yyyy";
                            ws.Cell(row, firstCol + 2).Value = t.GetOwnerInfo()?.DisplayName;
                            ws.Cell(row, firstCol + 3).Value = t.ProjectName;
                            ws.Cell(row, firstCol + 4).Value = t.TicketType;
                            ws.Cell(row, firstCol + 5).Value = t.TicketStatus.ToString();
                            ws.Cell(row, firstCol + 6).Value = t.Title;
                            ws.Cell(row, firstCol + 7).Value = t.GetAssignedToInfo()?.DisplayName ?? "";
                            ws.Cell(row, firstCol + 8).Value = t.CurrentStatusDate.DateTime;
                            ws.Cell(row, firstCol + 8).Style.NumberFormat.Format = "dd/MM/yyyy";
                            ws.Cell(row, firstCol + 9).Value = t.LastUpdateDate.DateTime;
                            ws.Cell(row, firstCol + 9).Style.NumberFormat.Format = "dd/MM/yyyy";
                            if (estimatedDate.HasValue)
                            {
                                ws.Cell(row, firstCol + 10).Value = estimatedDate.Value;
                                ws.Cell(row, firstCol + 10).Style.NumberFormat.Format = "dd/MM/yyyy";
                            }
                            else
                            {
                                ws.Cell(row, firstCol + 10).Value = "";
                            }
                            if (actualDate.HasValue)
                            {
                                ws.Cell(row, firstCol + 11).Value = actualDate.Value;
                                ws.Cell(row, firstCol + 11).Style.NumberFormat.Format = "dd/MM/yyyy";
                            }
                            else
                            {
                                ws.Cell(row, firstCol + 11).Value = "";
                            }

                            if (t.RemaningDays.HasValue)
                            {
                                ws.Cell(row, firstCol + 12).Value = t.RemaningDays.Value;
                            }
                            else
                            {
                                ws.Cell(row, firstCol + 12).Value = "";
                            }

                            ws.Cell(row, firstCol + 13).Value = StripHtml(t.Details);

                            // ---------- Row-wide styling ----------
                            var dataRange = ws.Range(row, firstCol, row, lastColAdj);
                            dataRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                            dataRange.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
                            dataRange.Style.Alignment.WrapText = true;
                            row++;
                        }

                        for (int k = 0; k < 2; k++)
                        {
                            var emptyRowRange = ws.Range(row, firstCol, row, lastColAdj);
                            emptyRowRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                            emptyRowRange.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
                            ws.Row(row).Height = 20;
                            row++;
                        }
                    }
                }
                else
                {
                    foreach (var t in tickets)
                    {
                        decimal? estVal = t.EstimatedDuration;
                        decimal? actVal = t.ActualDuration;
                        DateTime baseDate = t.CreatedDate.LocalDateTime;

                        DateTime? estimatedDate = t.DueDate.HasValue ? t.DueDate.Value.DateTime : (estVal.HasValue ? (DateTime?)baseDate.AddDays((double)estVal.Value) : null);
                        DateTime? actualDate = t.ResolutionDate.HasValue ? t.ResolutionDate.Value.DateTime : (actVal.HasValue ? (DateTime?)baseDate.AddDays((double)actVal.Value) : null);

                        ws.Cell(row, firstCol + 0).Value = row - firstDataRow + 1;
                        ws.Cell(row, firstCol + 1).Value = t.CreatedDate.DateTime;
                        ws.Cell(row, firstCol + 1).Style.NumberFormat.Format = "dd/MM/yyyy";
                        ws.Cell(row, firstCol + 2).Value = t.GetOwnerInfo()?.DisplayName;
                        ws.Cell(row, firstCol + 3).Value = t.ProjectName;
                        ws.Cell(row, firstCol + 4).Value = t.TicketType;
                        ws.Cell(row, firstCol + 5).Value = t.TicketStatus.ToString();
                        ws.Cell(row, firstCol + 6).Value = t.Title;
                        ws.Cell(row, firstCol + 7).Value = t.GetAssignedToInfo()?.DisplayName ?? "";
                        ws.Cell(row, firstCol + 8).Value = t.CurrentStatusDate.DateTime;
                        ws.Cell(row, firstCol + 8).Style.NumberFormat.Format = "dd/MM/yyyy";
                        ws.Cell(row, firstCol + 9).Value = t.LastUpdateDate.DateTime;
                        ws.Cell(row, firstCol + 9).Style.NumberFormat.Format = "dd/MM/yyyy";
                        if (estimatedDate.HasValue)
                        {
                            ws.Cell(row, firstCol + 10).Value = estimatedDate.Value;
                            ws.Cell(row, firstCol + 10).Style.NumberFormat.Format = "dd/MM/yyyy";
                        }
                        else
                        {
                            ws.Cell(row, firstCol + 10).Value = "";
                        }

                        if (actualDate.HasValue)
                        {
                            ws.Cell(row, firstCol + 11).Value = actualDate.Value;
                            ws.Cell(row, firstCol + 11).Style.NumberFormat.Format = "dd/MM/yyyy";
                        }
                        else
                        {
                            ws.Cell(row, firstCol + 11).Value = "";
                        }

                        if (t.RemaningDays.HasValue)
                        {
                            ws.Cell(row, firstCol + 12).Value = t.RemaningDays.Value;
                        }
                        else
                        {
                            ws.Cell(row, firstCol + 12).Value = "";
                        }

                        ws.Cell(row, firstCol + 13).Value = StripHtml(t.Details);

                        var dataRange = ws.Range(row, firstCol, row, lastColAdj);
                        dataRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                        dataRange.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
                        dataRange.Style.Alignment.WrapText = true;
                        row++;
                    }
                }

                int lastDataRow = row - 1;
                var wholeBlock = ws.Range(titleRow, firstCol, lastDataRow, lastColAdj);
                wholeBlock.Style.Border.OutsideBorder = XLBorderStyleValues.Medium;
                wholeBlock.Style.Border.InsideBorder = XLBorderStyleValues.Thin;

                ws.Column(firstCol + 0).Width = 6;
                ws.Column(firstCol + 1).Width = 13;
                ws.Column(firstCol + 2).Width = 13;
                ws.Column(firstCol + 3).Width = 12;
                ws.Column(firstCol + 4).Width = 12;
                ws.Column(firstCol + 5).Width = 11;
                ws.Column(firstCol + 6).Width = 55;
                ws.Column(firstCol + 7).Width = 14;
                ws.Column(firstCol + 8).Width = 17;
                ws.Column(firstCol + 9).Width = 17;
                ws.Column(firstCol + 10).Width = 15;
                ws.Column(firstCol + 11).Width = 15;
                ws.Column(firstCol + 12).Width = 9;
                ws.Column(firstCol + 13).Width = 40;
                ws.SheetView.FreezeRows(headerRow);

                using (var stream = new MemoryStream())
                {
                    workbook.SaveAs(stream);
                    stream.Position = 0;

                    return File(
                        stream.ToArray(),
                        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                        $"{projectTitle}_{listName}_{DateTime.Now:dd-MM-yyyy_HH:mm:ss}.xlsx");
                }
            }
        }

        private static string StripHtml(string html)
        {
            if (string.IsNullOrWhiteSpace(html))
                return string.Empty;

            var withBreaks = System.Text.RegularExpressions.Regex.Replace(
                html, @"<\s*br\s*/?>|</\s*p\s*>", "\n", System.Text.RegularExpressions.RegexOptions.IgnoreCase);

            var noTags = System.Text.RegularExpressions.Regex.Replace(withBreaks, "<.*?>", string.Empty);
            var decoded = System.Net.WebUtility.HtmlDecode(noTags);

            return decoded.Trim();
        }

        private static bool SanitizeListSettings(UserSetting userSettings, string userId)
        {
            bool changed = false;
            foreach (var ls in userSettings.ListSettings)
            {
                if (ls.ListName == "unassigned")
                {
                    var assignedFc = ls.FilterColumns.FirstOrDefault(fc => fc.ColumnName == "AssignedTo");
                    if (assignedFc == null)
                    {
                        ls.FilterColumns.Add(new UserTicketListFilterColumn("AssignedTo", null, null, typeof(string)));
                        changed = true;
                    }
                    else if (assignedFc.UseEqualityComparison != null || assignedFc.ColumnValue != null)
                    {
                        assignedFc.UseEqualityComparison = null;
                        assignedFc.ColumnValue = null;
                        changed = true;
                    }
                }
                else if (ls.ListName == "assignedToMe")
                {
                    var assignedFc = ls.FilterColumns.FirstOrDefault(fc => fc.ColumnName == "AssignedTo");
                    if (assignedFc == null)
                    {
                        ls.FilterColumns.Add(new UserTicketListFilterColumn("AssignedTo", true, userId));
                        changed = true;
                    }
                    else if (assignedFc.UseEqualityComparison != true || Convert.ToString(assignedFc.ColumnValue) != userId)
                    {
                        assignedFc.UseEqualityComparison = true;
                        assignedFc.ColumnValue = userId;
                        changed = true;
                    }
                }
                else if (ls.ListName == "mytickets")
                {
                    var ownerFc = ls.FilterColumns.FirstOrDefault(fc => fc.ColumnName == "Owner");
                    if (ownerFc == null)
                    {
                        ls.FilterColumns.Add(new UserTicketListFilterColumn("Owner", true, userId));
                        changed = true;
                    }
                    else if (ownerFc.UseEqualityComparison != true || Convert.ToString(ownerFc.ColumnValue) != userId)
                    {
                        ownerFc.UseEqualityComparison = true;
                        ownerFc.ColumnValue = userId;
                        changed = true;
                    }
                }
                else if (ls.ListName == "historytickets")
                {
                    var statusFc = ls.FilterColumns.FirstOrDefault(fc => fc.ColumnName == "TicketStatus");
                    if (statusFc == null)
                    {
                        ls.FilterColumns.Add(new UserTicketListFilterColumn("TicketStatus", true, TicketStatus.Closed));
                        changed = true;
                    }
                    else if (statusFc.UseEqualityComparison != true || Convert.ToString(statusFc.ColumnValue) != "Closed")
                    {
                        statusFc.UseEqualityComparison = true;
                        statusFc.ColumnValue = TicketStatus.Closed;
                        changed = true;
                    }
                }
                else if (ls.ListName == "holdtickets")
                {
                    var statusFc = ls.FilterColumns.FirstOrDefault(fc => fc.ColumnName == "TicketStatus");
                    if (statusFc == null)
                    {
                        ls.FilterColumns.Add(new UserTicketListFilterColumn("TicketStatus", true, TicketStatus.Hold));
                        changed = true;
                    }
                    else if (statusFc.UseEqualityComparison != true || Convert.ToString(statusFc.ColumnValue) != "Hold")
                    {
                        statusFc.UseEqualityComparison = true;
                        statusFc.ColumnValue = TicketStatus.Hold;
                        changed = true;
                    }
                }

                if (ls.ListName == "unassigned" || ls.ListName == "assignedToMe" || ls.ListName == "mytickets" || ls.ListName == "opentickets")
                {
                    var statusFc = ls.FilterColumns.FirstOrDefault(fc => fc.ColumnName == "TicketStatus");
                    if (statusFc != null && Convert.ToString(statusFc.ColumnValue) == "Closed")
                    {
                        ls.FilterColumns.Remove(statusFc);
                        changed = true;
                    }
                }
            }
            return changed;
        }

        // TODO : Added By Vishnu (01-10-2026)
        [HttpPost]
        [Route("delete-ticket")]
        public async Task<JsonResult> DeleteTicket(int ticketId)
        {
            var isUserAdmin = User.Identity.IsAuthenticated && (
                User.IsInRole("TdAdministrators") ||
                User.IsInRole("Administrator") ||
                User.IsInRole("Admin") ||
                string.Equals(User.Identity.Name, "admin", StringComparison.OrdinalIgnoreCase)
            );

            if (!isUserAdmin)
            {
                log.Warn($"Unauthorized ticket delete attempt for #{ticketId} by '{User.Identity.Name}'");
                return Json(new { success = false, message = "Access denied: Only administrators are authorized to permanently delete tickets." });
            }

            try
            {
                var adminName = User.Identity.Name;
                log.Info($"Admin '{adminName}' executing sp_HardDeleteSingleTicket for Ticket #{ticketId}");

                // Execute Stored Procedure
                var result = await Context.Database.SqlQuery<SpDeleteTicketResult>(
                    "EXEC dbo.sp_HardDeleteSingleTicket @TicketId = @p0", ticketId
                ).FirstOrDefaultAsync();

                if (result != null && result.Success == 1)
                {
                    log.Info($"Ticket #{ticketId} permanently deleted by '{adminName}' via SP.");
                    return Json(new { success = true, message = $"Ticket #{ticketId} was permanently deleted." });
                }
                else
                {
                    return Json(new { success = false, message = result?.Message ?? $"Failed to delete ticket #{ticketId}." });
                }
            }
            catch (Exception ex)
            {
                log.Error($"Error executing sp_HardDeleteSingleTicket for Ticket #{ticketId}", ex);
                return Json(new { success = false, message = "Failed to delete ticket: " + ex.Message });
            }
        }

        [HttpGet]
        [Route("daily-summary-modal")]
        public async Task<ActionResult> GetDailySummaryModal()
        {
            var userId = Context.SecurityProvider.CurrentUserId;
            var userName = User.Identity.Name;
            var today = DateTime.Today;

            var todayRuns = await Context.TaskRuns
                .Where(r => (r.StartedBy == userId || r.StartedBy == userName) && DbFunctions.TruncateTime(r.StartDateTime) == today)
                .OrderByDescending(r => r.StartDateTime)
                .ToListAsync();

            var workedTicketIds = todayRuns.Select(r => r.TicketId).Distinct().ToList();

            var workedTickets = await Context.Tickets
                .Where(t => workedTicketIds.Contains(t.TicketId))
                .ToDictionaryAsync(t => t.TicketId);

            double totalWorkedSecs = 0;
            foreach (var run in todayRuns)
            {
                var stop = run.StopDateTime ?? DateTime.Now;
                var duration = (stop - run.StartDateTime).TotalSeconds;
                if (duration > 0) totalWorkedSecs += duration;
            }

            var totalSpan = TimeSpan.FromSeconds(totalWorkedSecs);
            string formattedTotalWorked = string.Format("{0}h {1}m", (int)totalSpan.TotalHours, totalSpan.Minutes);

            var nextTickets = await Context.Tickets
                .Where(t => (t.AssignedTo == userId || t.AssignedTo == userName)
                            && t.TicketStatus == TicketStatus.Active
                            && !workedTicketIds.Contains(t.TicketId))
                .OrderByDescending(t => t.Priority == "High" ? 3 : (t.Priority == "Medium" ? 2 : 1))
                .ThenBy(t => t.TargetDate ?? t.DueDate ?? DateTime.MaxValue)
                .Take(7)
                .ToListAsync();

            ViewBag.TodayRuns = todayRuns;
            ViewBag.WorkedTickets = workedTickets;
            ViewBag.TotalWorkedDuration = formattedTotalWorked;
            ViewBag.NextTickets = nextTickets;
            ViewBag.TodayDateStr = today.ToString("dd MMM yyyy");

            return PartialView("_DailySummaryModal");
        }
    }

    public class SpDeleteTicketResult
    {
        public int Success { get; set; }
        public string Message { get; set; }
    }
}