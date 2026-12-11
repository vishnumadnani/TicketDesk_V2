using ClosedXML.Excel;
using log4net;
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
    [VgAuthorization]
    [RoutePrefix("reports")]
    public class ReportsController : Controller
    {
        private TdDomainContext Context { get; set; }
        private static readonly ILog log = LogManager.GetLogger("ErrorAppender");

        public ReportsController(TdDomainContext context)
        {
            Context = context;
        }

        // GET: Reports
        [Route("")]
        [Route("index")]
        public async Task<ActionResult> Index(int? page)
        {
            var pageNumber = page ?? 1;
            var userId = Context.SecurityProvider.CurrentUserId;
            if (string.IsNullOrEmpty(userId) && User.Identity.IsAuthenticated)
            {
                userId = Microsoft.AspNet.Identity.IdentityExtensions.GetUserId(User.Identity);
            }
            var listName = "reports";

            var userSettings = await Context.UserSettingsManager.GetSettingsForUserAsync(userId);
            var reportListSetting = userSettings.GetUserListSettingByName(listName);

            if (reportListSetting == null)
            {
                reportListSetting = new UserTicketListSetting(listName, "Reports", 12, true);
                userSettings.ListSettings.Add(reportListSetting);
            }

            var today = DateTime.Today;
            var sevenDaysAgo = today.AddDays(-6);
            var default7DaysRange = sevenDaysAgo.ToString("yyyy-MM-dd") + " - " + today.ToString("yyyy-MM-dd");

            // Ensure ItemsPerPage is set to 1000000 so all records load without pagination
            if (reportListSetting.ItemsPerPage < 1000000)
            {
                reportListSetting.ItemsPerPage = 1000000;
            }

            // Set DateType and ReportDateRange for default 7-days filtering on initial page load
            var dtCol = reportListSetting.FilterColumns.FirstOrDefault(fc => fc.ColumnName == "DateType");
            if (dtCol == null)
            {
                reportListSetting.FilterColumns.Add(new UserTicketListFilterColumn("DateType", true, "CreatedDate", typeof(string)));
            }
            else
            {
                dtCol.ColumnValue = "CreatedDate";
            }

            var drCol = reportListSetting.FilterColumns.FirstOrDefault(fc => fc.ColumnName == "ReportDateRange");
            if (drCol == null)
            {
                reportListSetting.FilterColumns.Add(new UserTicketListFilterColumn("ReportDateRange", true, default7DaysRange, typeof(string)));
            }
            else if (drCol.ColumnValue == null || drCol.ColumnValue.ToString() == (DateTime.Today.ToString("yyyy-MM-dd") + " - " + DateTime.Today.ToString("yyyy-MM-dd")))
            {
                drCol.ColumnValue = default7DaysRange;
            }

            await SaveUserSettingsDirectAsync(userSettings);

            ViewBag.FromList = listName;
            ViewBag.IsInitialLoad = false;

            var viewModel = await TicketCenterListViewModel.GetViewModelAsync(pageNumber, listName, Context, userId);

            if (viewModel.CurrentListSetting != null)
            {
                var vDt = viewModel.CurrentListSetting.FilterColumns.FirstOrDefault(fc => fc.ColumnName == "DateType");
                if (vDt == null)
                {
                    viewModel.CurrentListSetting.FilterColumns.Add(new UserTicketListFilterColumn("DateType", true, "CreatedDate", typeof(string)));
                }
                else
                {
                    vDt.ColumnValue = "CreatedDate";
                }

                var vDr = viewModel.CurrentListSetting.FilterColumns.FirstOrDefault(fc => fc.ColumnName == "ReportDateRange");
                if (vDr == null)
                {
                    viewModel.CurrentListSetting.FilterColumns.Add(new UserTicketListFilterColumn("ReportDateRange", true, default7DaysRange, typeof(string)));
                }
                else if (vDr.ColumnValue == null || vDr.ColumnValue.ToString() == (DateTime.Today.ToString("yyyy-MM-dd") + " - " + DateTime.Today.ToString("yyyy-MM-dd")))
                {
                    vDr.ColumnValue = default7DaysRange;
                }
            }

            if (Request.IsAjaxRequest())
            {
                return PartialView("_ReportsList", viewModel);
            }
            return View(viewModel);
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

        [Route("pageList/{page:int?}")]
        public async Task<ActionResult> PageList(int? page)
        {
            return await GetReportsListPartial(page);
        }

        [HttpPost]
        [Route("updatePageSize/{pageSize:int}")]
        public async Task<ActionResult> UpdatePageSize(int pageSize)
        {
            if (pageSize <= 0)
            {
                return Json(new { success = false, message = "Invalid page size" });
            }

            var uId = Context.SecurityProvider.CurrentUserId;
            if (string.IsNullOrEmpty(uId) && User.Identity.IsAuthenticated)
            {
                uId = Microsoft.AspNet.Identity.IdentityExtensions.GetUserId(User.Identity);
            }

            var userSetting = await Context.UserSettingsManager.GetSettingsForUserAsync(uId);
            var activeListSetting = userSetting.GetUserListSettingByName("reports") ?? userSetting.ListSettings.FirstOrDefault();

            if (activeListSetting != null)
            {
                activeListSetting.ItemsPerPage = pageSize;
                await SaveUserSettingsDirectAsync(userSetting);
                return Json(new { success = true, listName = "reports", pageSize = pageSize });
            }

            return Json(new { success = false, message = "Report list setting not found" });
        }

        [HttpPost]
        [Route("filterList/{page:int?}")]
        public async Task<ActionResult> FilterList(
            int? page,
            int pageSize = 12,
            string ticketStatus = null,
            string priority = null,
            string owner = null,
            string assignedTo = null,
            string category = null,
            string dateType = "CreatedDate",
            string reportDateRange = null)
        {
            var listName = "reports";
            var uId = Context.SecurityProvider.CurrentUserId;
            if (string.IsNullOrEmpty(uId) && User.Identity.IsAuthenticated)
            {
                uId = Microsoft.AspNet.Identity.IdentityExtensions.GetUserId(User.Identity);
            }

            var userSetting = await Context.UserSettingsManager.GetSettingsForUserAsync(uId);
            var currentListSetting = userSetting.GetUserListSettingByName(listName) ?? new UserTicketListSetting(listName, "Reports", 12, true);

            pageSize = 1000000;
            if (pageSize > 0)
            {
                currentListSetting.ItemsPerPage = pageSize;
            }

            // Persist DB filter settings (Status, Owner, AssignedTo, Category, Priority) in user settings
            currentListSetting.ModifyFilterSettings(pageSize, ticketStatus, owner, assignedTo, category, priority, null);

            var today = DateTime.Today;
            var sevenDaysAgo = today.AddDays(-6);
            var default7DaysRange = sevenDaysAgo.ToString("yyyy-MM-dd") + " - " + today.ToString("yyyy-MM-dd");
            var effectiveDateType = string.IsNullOrWhiteSpace(dateType) ? "CreatedDate" : dateType;
            var effectiveDateRange = string.IsNullOrWhiteSpace(reportDateRange) ? default7DaysRange : reportDateRange;

            var dtCol = currentListSetting.FilterColumns.FirstOrDefault(fc => fc.ColumnName == "DateType");
            if (dtCol == null)
            {
                currentListSetting.FilterColumns.Add(new UserTicketListFilterColumn("DateType", true, effectiveDateType, typeof(string)));
            }
            else
            {
                dtCol.ColumnValue = effectiveDateType;
            }

            var drCol = currentListSetting.FilterColumns.FirstOrDefault(fc => fc.ColumnName == "ReportDateRange");
            if (drCol == null)
            {
                currentListSetting.FilterColumns.Add(new UserTicketListFilterColumn("ReportDateRange", true, effectiveDateRange, typeof(string)));
            }
            else
            {
                drCol.ColumnValue = effectiveDateRange;
            }

            await SaveUserSettingsDirectAsync(userSetting);

            return await GetReportsListPartial(page ?? 1, effectiveDateType, effectiveDateRange);
        }

        [HttpPost]
        [Route("resetFilters")]
        public async Task<ActionResult> ResetFilters()
        {
            var listName = "reports";
            var uId = Context.SecurityProvider.CurrentUserId;
            if (string.IsNullOrEmpty(uId) && User.Identity.IsAuthenticated)
            {
                uId = Microsoft.AspNet.Identity.IdentityExtensions.GetUserId(User.Identity);
            }

            var userSetting = await Context.UserSettingsManager.GetSettingsForUserAsync(uId);
            var currentListSetting = userSetting.GetUserListSettingByName(listName);

            var today = DateTime.Today;
            var sevenDaysAgo = today.AddDays(-6);
            var default7DaysRange = sevenDaysAgo.ToString("yyyy-MM-dd") + " - " + today.ToString("yyyy-MM-dd");

            if (currentListSetting != null)
            {
                currentListSetting.FilterColumns.Clear();
                currentListSetting.FilterColumns.Add(new UserTicketListFilterColumn("DateType", true, "CreatedDate", typeof(string)));
                currentListSetting.FilterColumns.Add(new UserTicketListFilterColumn("ReportDateRange", true, default7DaysRange, typeof(string)));
                await SaveUserSettingsDirectAsync(userSetting);
            }

            return await GetReportsListPartial(1, "CreatedDate", default7DaysRange);
        }

        [Route("sortList/{page:int?}")]
        public async Task<ActionResult> SortList(
            int? page,
            string columnName,
            bool isMultiSort = false)
        {
            var listName = "reports";
            var uId = Context.SecurityProvider.CurrentUserId;
            var userSetting = await Context.UserSettingsManager.GetSettingsForUserAsync(uId);
            var currentListSetting = userSetting.GetUserListSettingByName(listName) ?? new UserTicketListSetting(listName, "Reports", 12, true);

            var sortCol = currentListSetting.SortColumns.SingleOrDefault(sc => sc.ColumnName == columnName);

            if (isMultiSort)
            {
                if (sortCol != null)
                {
                    if (currentListSetting.SortColumns.Count > 1)
                    {
                        currentListSetting.SortColumns.Remove(sortCol);
                    }
                }
                else
                {
                    currentListSetting.SortColumns.Add(new UserTicketListSortColumn(columnName, ColumnSortDirection.Ascending));
                }
            }
            else
            {
                if (sortCol != null)
                {
                    sortCol.SortDirection = (sortCol.SortDirection == ColumnSortDirection.Ascending) ? ColumnSortDirection.Descending : ColumnSortDirection.Ascending;
                }
                else
                {
                    currentListSetting.SortColumns.Clear();
                    currentListSetting.SortColumns.Add(new UserTicketListSortColumn(columnName, ColumnSortDirection.Ascending));
                }
            }

            await SaveUserSettingsDirectAsync(userSetting);

            return await GetReportsListPartial(page);
        }

        [HttpGet]
        [Route("ExportReportsExcel")]
        [AllowAnonymous]
        public async Task<ActionResult> ExportReportsExcel(string projectName)
        {
            var listName = "reports";
            var userId = Context.SecurityProvider?.CurrentUserId;
            if (string.IsNullOrWhiteSpace(userId) && User.Identity != null && User.Identity.IsAuthenticated)
            {
                userId = Microsoft.AspNet.Identity.IdentityExtensions.GetUserId(User.Identity);
            }

            var userSettings = await Context.UserSettingsManager.GetSettingsForUserAsync(userId);
            var currentList = userSettings?.GetUserListSettingByName(listName) ?? new UserTicketListSetting(listName, "Reports", 0, true);

            var filterCols = currentList.FilterColumns
                .Select(x => new FilterColumn
                {
                    ColumnName = x.ColumnName,
                    ColumnValue = Convert.ToString(x.ColumnValue),
                    Operator = (x.UseEqualityComparison.HasValue && !x.UseEqualityComparison.Value) ? "!=" : "="
                })
                .ToList();

            var sortCols = currentList.SortColumns
                .Select(x => new SortColumn { ColumnName = x.ColumnName, SortDirection = Convert.ToString(x.SortDirection) })
                .ToList();

            var projectId = await Context.UserSettingsManager.GetUserSelectedProjectIdAsync(Context);
            var ticketManager = DependencyResolver.Current.GetService<TicketManager>();

            if (projectId != default(int))
            {
                filterCols.Add(new FilterColumn { ColumnName = "Tickets.ProjectId", ColumnValue = Convert.ToString(projectId) });
            }

            if (!string.IsNullOrWhiteSpace(projectName))
            {
                var pNames = projectName.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries).Select(s => s.Trim()).ToList();
                if (pNames.Any())
                {
                    filterCols.Add(new FilterColumn { ColumnName = "Projects.ProjectName", ColumnValue = string.Join(",", pNames), Operator = pNames.Count > 1 ? "IN" : "=" });
                }
            }

            // Execute GetTicketsAsync (which uses usp_GetTickets_V1) so Reports Export matches UI screen exactly
            var result = await ticketManager.GetTicketsAsync(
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

            using (var workbook = new XLWorkbook())
            {
                var worksheet = workbook.Worksheets.Add("Reports");
                var currentRow = 1;

                worksheet.Cell(currentRow, 1).Value = "Ticket ID";
                worksheet.Cell(currentRow, 2).Value = "Title";
                worksheet.Cell(currentRow, 3).Value = "Project";
                worksheet.Cell(currentRow, 4).Value = "Status";
                worksheet.Cell(currentRow, 5).Value = "Owner";
                worksheet.Cell(currentRow, 6).Value = "Assigned To";
                worksheet.Cell(currentRow, 7).Value = "Type";
                worksheet.Cell(currentRow, 8).Value = "Category";
                worksheet.Cell(currentRow, 9).Value = "Priority";
                worksheet.Cell(currentRow, 10).Value = "Rework Count";
                worksheet.Cell(currentRow, 11).Value = "Live Date";
                worksheet.Cell(currentRow, 12).Value = "+/- Days";
                worksheet.Cell(currentRow, 13).Value = "Approx. Comp. Date";
                worksheet.Cell(currentRow, 14).Value = "Received Date";
                worksheet.Cell(currentRow, 15).Value = "Approved Date";
                worksheet.Cell(currentRow, 16).Value = "Created Date";

                var headerRange = worksheet.Range(1, 1, 1, 16);
                headerRange.Style.Font.Bold = true;
                headerRange.Style.Fill.BackgroundColor = XLColor.FromHtml("#3B7DFD");
                headerRange.Style.Font.FontColor = XLColor.White;

                foreach (var ticket in tickets)
                {
                    currentRow++;
                    var ownerInfo = ticket.GetOwnerInfo();
                    var ownerName = (ownerInfo != null && !string.IsNullOrWhiteSpace(ownerInfo.DisplayName)) ? ownerInfo.DisplayName : (ticket.Owner ?? ticket.CreatedBy ?? "");

                    var assignedInfo = ticket.GetAssignedToInfo();
                    var assignedName = (assignedInfo != null && !string.IsNullOrWhiteSpace(assignedInfo.DisplayName)) ? assignedInfo.DisplayName : (ticket.AssignedTo ?? "");
                    if (string.IsNullOrWhiteSpace(assignedName) || assignedName.Equals("Unassigned", StringComparison.OrdinalIgnoreCase)) { assignedName = "-"; }

                    worksheet.Cell(currentRow, 1).SetValue(ticket.TicketId);
                    worksheet.Cell(currentRow, 2).SetValue(ticket.Title ?? "");
                    worksheet.Cell(currentRow, 3).SetValue(ticket.ProjectName ?? (ticket.Project != null ? ticket.Project.ProjectName : ""));
                    worksheet.Cell(currentRow, 4).SetValue(ticket.TicketStatus.ToString());
                    worksheet.Cell(currentRow, 5).SetValue(ownerName);
                    worksheet.Cell(currentRow, 6).SetValue(assignedName);
                    worksheet.Cell(currentRow, 7).SetValue(ticket.TicketType ?? "");
                    worksheet.Cell(currentRow, 8).SetValue(ticket.Category ?? "");
                    worksheet.Cell(currentRow, 9).SetValue(ticket.Priority ?? "");
                    worksheet.Cell(currentRow, 10).SetValue(ticket.ReworkCount ?? 0);
                    worksheet.Cell(currentRow, 11).SetValue(ticket.TargetDate.HasValue ? ticket.TargetDate.Value.LocalDateTime.ToString("MM/dd/yyyy") : (!string.IsNullOrEmpty(ticket.TargetDateAsString) ? ticket.TargetDateAsString : ""));
                    worksheet.Cell(currentRow, 12).SetValue(ticket.RemaningDays.HasValue ? ticket.RemaningDays.Value.ToString() : "");
                    worksheet.Cell(currentRow, 13).SetValue(ticket.DueDate.HasValue ? ticket.DueDate.Value.LocalDateTime.ToString("MM/dd/yyyy") : (!string.IsNullOrEmpty(ticket.DueDateAsString) ? ticket.DueDateAsString : ""));
                    worksheet.Cell(currentRow, 14).SetValue(ticket.ReceivedDate.HasValue ? ticket.ReceivedDate.Value.LocalDateTime.ToString("MM/dd/yyyy") : (!string.IsNullOrEmpty(ticket.ReceivedDateAsString) ? ticket.ReceivedDateAsString : ""));
                    worksheet.Cell(currentRow, 15).SetValue(ticket.ApprovedDateTime.HasValue ? ticket.ApprovedDateTime.Value.LocalDateTime.ToString("MM/dd/yyyy hh:mm tt") : (!string.IsNullOrEmpty(ticket.ApprovedDateTimeAsString) ? ticket.ApprovedDateTimeAsString : ""));
                    worksheet.Cell(currentRow, 16).SetValue(ticket.CreatedDate.LocalDateTime.ToString("MM/dd/yyyy hh:mm tt"));
                }

                worksheet.Columns().AdjustToContents();

                for (int col = 1; col <= 16; col++)
                {
                    if (worksheet.Column(col).Width < 15)
                    {
                        worksheet.Column(col).Width = 15;
                    }
                }
                worksheet.Column(1).Width = Math.Max(worksheet.Column(1).Width, 12);  // Ticket ID
                worksheet.Column(2).Width = Math.Max(worksheet.Column(2).Width, 32);  // Title
                worksheet.Column(3).Width = Math.Max(worksheet.Column(3).Width, 18);  // Project
                worksheet.Column(5).Width = Math.Max(worksheet.Column(5).Width, 22);  // Owner
                worksheet.Column(6).Width = Math.Max(worksheet.Column(6).Width, 22);  // Assigned To
                worksheet.Column(11).Width = Math.Max(worksheet.Column(11).Width, 18); // Live Date
                worksheet.Column(13).Width = Math.Max(worksheet.Column(13).Width, 20); // Approx. Comp. Date
                worksheet.Column(14).Width = Math.Max(worksheet.Column(14).Width, 18); // Received Date
                worksheet.Column(15).Width = Math.Max(worksheet.Column(15).Width, 26); // Approved Date
                worksheet.Column(16).Width = Math.Max(worksheet.Column(16).Width, 26); // Created Date

                using (var stream = new MemoryStream())
                {
                    workbook.SaveAs(stream);
                    var content = stream.ToArray();
                    return File(content, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"Ticket_Reports_{DateTime.Now:yyyyMMddHHmmss}.xlsx");
                }
            }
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

        private async Task<ActionResult> GetReportsListPartial(int? page, string dateType = null, string reportDateRange = null)
        {
            var pageNumber = page ?? 1;
            var listName = "reports";
            ViewBag.FromList = listName;
            ViewBag.IsInitialLoad = false;

            var userId = Context.SecurityProvider.CurrentUserId;
            if (string.IsNullOrEmpty(userId) && User.Identity.IsAuthenticated)
            {
                userId = Microsoft.AspNet.Identity.IdentityExtensions.GetUserId(User.Identity);
            }

            var today = DateTime.Today;
            var sevenDaysAgo = today.AddDays(-6);
            var default7DaysRange = sevenDaysAgo.ToString("yyyy-MM-dd") + " - " + today.ToString("yyyy-MM-dd");

            var userSetting = await Context.UserSettingsManager.GetSettingsForUserAsync(userId);
            var currentListSetting = userSetting.GetUserListSettingByName(listName) ?? new UserTicketListSetting(listName, "Reports", 12, true);

            string effectiveDateType = dateType;
            if (string.IsNullOrWhiteSpace(effectiveDateType) && currentListSetting != null)
            {
                var existingDt = currentListSetting.FilterColumns.FirstOrDefault(fc => fc.ColumnName == "DateType");
                if (existingDt != null && existingDt.ColumnValue != null && !string.IsNullOrWhiteSpace(existingDt.ColumnValue.ToString()))
                {
                    effectiveDateType = existingDt.ColumnValue.ToString();
                }
            }
            if (string.IsNullOrWhiteSpace(effectiveDateType))
            {
                effectiveDateType = "CreatedDate";
            }

            string effectiveDateRange = reportDateRange;
            if (string.IsNullOrWhiteSpace(effectiveDateRange) && currentListSetting != null)
            {
                var existingDr = currentListSetting.FilterColumns.FirstOrDefault(fc => fc.ColumnName == "ReportDateRange");
                if (existingDr != null && existingDr.ColumnValue != null && !string.IsNullOrWhiteSpace(existingDr.ColumnValue.ToString()))
                {
                    effectiveDateRange = existingDr.ColumnValue.ToString();
                }
            }
            if (string.IsNullOrWhiteSpace(effectiveDateRange) || effectiveDateRange == (DateTime.Today.ToString("yyyy-MM-dd") + " - " + DateTime.Today.ToString("yyyy-MM-dd")))
            {
                effectiveDateRange = default7DaysRange;
            }

            if (currentListSetting != null)
            {
                var dtCol = currentListSetting.FilterColumns.FirstOrDefault(fc => fc.ColumnName == "DateType");
                if (dtCol == null)
                {
                    currentListSetting.FilterColumns.Add(new UserTicketListFilterColumn("DateType", true, effectiveDateType, typeof(string)));
                }
                else
                {
                    dtCol.ColumnValue = effectiveDateType;
                }

                var drCol = currentListSetting.FilterColumns.FirstOrDefault(fc => fc.ColumnName == "ReportDateRange");
                if (drCol == null)
                {
                    currentListSetting.FilterColumns.Add(new UserTicketListFilterColumn("ReportDateRange", true, effectiveDateRange, typeof(string)));
                }
                else
                {
                    drCol.ColumnValue = effectiveDateRange;
                }

                await SaveUserSettingsDirectAsync(userSetting);
            }

            var viewModel = await TicketCenterListViewModel.GetViewModelAsync(pageNumber, listName, Context, userId);

            if (viewModel.CurrentListSetting != null)
            {
                var vDt = viewModel.CurrentListSetting.FilterColumns.FirstOrDefault(fc => fc.ColumnName == "DateType");
                if (vDt == null)
                {
                    viewModel.CurrentListSetting.FilterColumns.Add(new UserTicketListFilterColumn("DateType", true, effectiveDateType, typeof(string)));
                }
                else
                {
                    vDt.ColumnValue = effectiveDateType;
                }

                var vDr = viewModel.CurrentListSetting.FilterColumns.FirstOrDefault(fc => fc.ColumnName == "ReportDateRange");
                if (vDr == null)
                {
                    viewModel.CurrentListSetting.FilterColumns.Add(new UserTicketListFilterColumn("ReportDateRange", true, effectiveDateRange, typeof(string)));
                }
                else
                {
                    vDr.ColumnValue = effectiveDateRange;
                }
            }

            if (Request.IsAjaxRequest())
            {
                return PartialView("_ReportsList", viewModel);
            }
            return View("Index", viewModel);
        }
    }
}