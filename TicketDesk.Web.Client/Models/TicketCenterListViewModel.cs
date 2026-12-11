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

using log4net;
using Microsoft.AspNet.Identity;
using PagedList;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Threading.Tasks;
using System.Web.Mvc;
using TicketDesk.Domain;
using TicketDesk.Domain.Model;
using TicketDesk.Domain.Model.ViewModel;
using TicketDesk.Web.Identity;
using TicketDesk.Web.Identity.Model;

namespace TicketDesk.Web.Client.Models
{
    public class TicketCenterListViewModel
    {
        private FilterBarViewModel _filterBar;
        private static readonly ILog log = LogManager.GetLogger("ErrorAppender");

        public static async Task<TicketCenterListViewModel> GetViewModelAsync(int currentPage, string listName, TdDomainContext context, string userId, bool? isTaskRunning = null)
        {
            var userSettings = await context.UserSettingsManager.GetSettingsForUserAsync(userId);

            var tdAccountManager = DependencyResolver.Current.GetService<TicketDeskAccountManager>();
            var userSettingsListSettings = userSettings.ListSettings
                    .Where(x => x.ListName == "livetickets"
                                ? tdAccountManager.HasPermission(userId, "TicketActivity", "Live", true)
                                : (x.ListName == "holdtickets"
                                    ? tdAccountManager.HasPermission(userId, "TicketActivity", "Hold", true)
                                    : tdAccountManager.HasPermission(userId, "tickets", x.ListName, true)))
                    .ToList();

            var currentSetting = userSettings.GetUserListSettingByName(listName);
            if (currentSetting == null)
            {
                var openSetting = userSettings.GetUserListSettingByName("opentickets") 
                                  ?? userSettingsListSettings.FirstOrDefault()
                                  ?? userSettings.ListSettings.FirstOrDefault();

                // TODO: Added By Vishnu 30-10-2026 - Default fallback sort to TicketId Ascending
                var sortCols = (openSetting != null && openSetting.SortColumns != null && openSetting.SortColumns.Any())
                    ? openSetting.SortColumns.Select(s => new UserTicketListSortColumn(s.ColumnName, s.SortDirection)).ToList()
                    : new List<UserTicketListSortColumn> { new UserTicketListSortColumn("TicketId", ColumnSortDirection.Ascending) };

                var filterCols = (openSetting != null && openSetting.FilterColumns != null)
                    ? openSetting.FilterColumns.Select(f => new UserTicketListFilterColumn(f.ColumnName, f.UseEqualityComparison, f.ColumnValue)).ToList()
                    : new List<UserTicketListFilterColumn>();

                currentSetting = new UserTicketListSetting(
                    string.IsNullOrWhiteSpace(listName) ? "all" : listName,
                    string.Equals(listName, "all", StringComparison.OrdinalIgnoreCase) ? "All" : "All Tickets",
                    0,
                    openSetting != null && openSetting.ItemsPerPage > 0 ? openSetting.ItemsPerPage : 12,
                    sortCols,
                    filterCols,
                    new List<string>()
                );
            }
            else if (currentSetting.ItemsPerPage <= 0)
            {
                currentSetting.ItemsPerPage = 12;
            }

            var allowedProjectIds = GetAllowedProjectIds(userId);
            var selectedProjectIds = await context.UserSettingsManager.GetUserSelectedProjectIdsAsync(context, userId);

            var allowedProjects = context.Projects.AsNoTracking()
                .Where(p => allowedProjectIds.Contains(p.ProjectId))
                .OrderBy(p => p.DisplayOrder).ThenBy(p => p.ProjectName)
                .ToList();

            var vm = new TicketCenterListViewModel()
            {
                UserListSettings = userSettingsListSettings.OrderBy(l => l.ListMenuDisplayOrder),
                CurrentPage = currentPage,
                CurrentListSetting = currentSetting,
                AllowedProjects = allowedProjects
            };

            if (selectedProjectIds != null && selectedProjectIds.Count > 0 && !selectedProjectIds.Contains(0))
            {
                if (selectedProjectIds.Contains(-1))
                {
                    vm.SelectedProjectIds = new List<int> { -1 };
                    vm.IsAllProjectsSelected = false;
                    vm.SelectedProjectsTitle = "None";
                }
                else
                {
                    vm.SelectedProjectIds = selectedProjectIds.Where(id => allowedProjectIds.Contains(id)).ToList();
                    if (vm.SelectedProjectIds.Count == 0 || (allowedProjects.Count > 0 && vm.SelectedProjectIds.Count == allowedProjects.Count))
                    {
                        vm.IsAllProjectsSelected = true;
                        vm.SelectedProjectsTitle = "All Project";
                    }
                    else if (vm.SelectedProjectIds.Count == 1)
                    {
                        var proj = allowedProjects.FirstOrDefault(p => p.ProjectId == vm.SelectedProjectIds[0]);
                        vm.IsAllProjectsSelected = false;
                        vm.SelectedProjectsTitle = proj != null ? proj.ProjectName : "1 Selected";
                    }
                    else
                    {
                        vm.IsAllProjectsSelected = false;
                        vm.SelectedProjectsTitle = vm.SelectedProjectIds.Count + " Selected";
                    }
                }
            }
            else
            {
                vm.SelectedProjectIds = new List<int>();
                vm.IsAllProjectsSelected = true;
                vm.SelectedProjectsTitle = "All Project";
            }

            // Check running task filter state (Open Tickets tab)
            bool runningTaskFilterActive = false;
            if (string.Equals(listName, "opentickets", StringComparison.OrdinalIgnoreCase))
            {
                if (isTaskRunning.HasValue)
                {
                    runningTaskFilterActive = isTaskRunning.Value;
                }
                else
                {
                    try
                    {
                        var httpReq = System.Web.HttpContext.Current != null ? System.Web.HttpContext.Current.Request : null;
                        if (httpReq != null)
                        {
                            var formVal = httpReq["isTaskRunning"];
                            if (!string.IsNullOrEmpty(formVal))
                            {
                                bool.TryParse(formVal, out runningTaskFilterActive);
                            }
                            else
                            {
                                var cookieKey = "TD_RunningTask_" + (userId ?? "default");
                                var cookie = httpReq.Cookies[cookieKey];
                                if (cookie != null && !string.IsNullOrEmpty(cookie.Value))
                                {
                                    bool.TryParse(cookie.Value, out runningTaskFilterActive);
                                }
                            }
                        }
                    }
                    catch { }
                }
            }
            vm.IsTaskRunning = runningTaskFilterActive;

            vm.Tickets = await vm.ListTicketsAsync(currentPage, context, listName, null, runningTaskFilterActive);

            try
            {
                var kanbanListName = listName + "_kanban";
                int countToFetch = Math.Max(vm.Tickets.TotalItemCount, 1000);
                var kanbanPaged = await vm.ListTicketsAsync(1, context, kanbanListName, countToFetch, runningTaskFilterActive);
                vm.KanbanTickets = kanbanPaged;
            }
            catch (Exception ex)
            {
                log.Error("Error loading KanbanTickets in GetViewModelAsync", ex);
                vm.KanbanTickets = vm.Tickets;
            }

            try
            {
                var tm = DependencyResolver.Current.GetService<TicketManager>();
                var effectiveProjectIds = await GetEffectiveProjectIdsAsync(context, userId);

                var tabNames = new List<string> { "all" };
                if (userSettingsListSettings != null)
                {
                    foreach (var s in userSettingsListSettings)
                    {
                        if (!string.IsNullOrWhiteSpace(s.ListName) && !tabNames.Contains(s.ListName, StringComparer.OrdinalIgnoreCase))
                        {
                            tabNames.Add(s.ListName);
                        }
                    }
                }

                foreach (var tab in tabNames)
                {
                    if (string.Equals(tab, listName, StringComparison.OrdinalIgnoreCase))
                    {
                        vm.ListCounts[tab] = vm.Tickets.TotalItemCount;
                        continue;
                    }

                    if (tm != null)
                    {
                        var tabSetting = userSettings.GetUserListSettingByName(tab);
                        var tabFilterCols = (tabSetting != null && tabSetting.FilterColumns != null)
                            ? tabSetting.FilterColumns.Select(x => new FilterColumn()
                            {
                                ColumnName = x.ColumnName,
                                ColumnValue = Convert.ToString(x.ColumnValue),
                                Operator = (x.UseEqualityComparison.HasValue && !x.UseEqualityComparison.Value) ? "!=" : "="
                            }).ToList()
                            : new List<FilterColumn>();

                        if (effectiveProjectIds.Count == 1)
                        {
                            tabFilterCols.Add(new FilterColumn() { ColumnName = "Tickets.ProjectId", ColumnValue = Convert.ToString(effectiveProjectIds[0]) });
                        }
                        else if (effectiveProjectIds.Count > 1)
                        {
                            tabFilterCols.Add(new FilterColumn() { ColumnName = "Tickets.ProjectId", ColumnValue = string.Join(",", effectiveProjectIds), Operator = "IN" });
                        }

                        var tabRes = await tm.GetTicketsAsync(new Domain.Model.ViewModel.TicketSearchRequest()
                        {
                            FilterColumns = tabFilterCols,
                            PageNumber = 1,
                            PageSize = 1,
                            SortColumns = new List<SortColumn>(),
                            UserId = userId,
                            listName = tab
                        }, log);

                        vm.ListCounts[tab] = tabRes != null ? tabRes.TotalCount : 0;
                    }
                }
            }
            catch (Exception ex)
            {
                log.Error("Error calculating tab counts in GetViewModelAsync", ex);
            }

            return vm;
        }

        public static async Task<List<int>> GetEffectiveProjectIdsAsync(TdDomainContext context, string userId)
        {
            var selectedProjectIds = await context.UserSettingsManager.GetUserSelectedProjectIdsAsync(context, userId);
            var allowedProjectIds = GetAllowedProjectIds(userId);

            List<int> effectiveProjectIds;
            if (selectedProjectIds != null && selectedProjectIds.Count > 0 && !selectedProjectIds.Contains(0))
            {
                if (selectedProjectIds.Contains(-1))
                {
                    return new List<int> { -1 };
                }
                effectiveProjectIds = selectedProjectIds.Where(id => allowedProjectIds.Contains(id)).ToList();
                if (effectiveProjectIds.Count == 0 || (allowedProjectIds.Count > 0 && effectiveProjectIds.Count == allowedProjectIds.Count))
                {
                    effectiveProjectIds = allowedProjectIds;
                }
            }
            else
            {
                effectiveProjectIds = allowedProjectIds;
            }

            if (effectiveProjectIds.Count == 0)
            {
                effectiveProjectIds = allowedProjectIds;
            }
            return effectiveProjectIds;
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="TicketCenterListViewModel" /> class.
        /// </summary>
        private TicketCenterListViewModel()
        {
            DisplayProjects = false;
            ListCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            AllowedProjects = new List<Project>();
            SelectedProjectIds = new List<int>();
            IsAllProjectsSelected = true;
            SelectedProjectsTitle = "All Project";
        }

        public Dictionary<string, int> ListCounts { get; set; }

        public int CurrentPage { get; set; }

        public bool DisplayProjects { get; set; }

        public TicketDeskUserManager UserManager
        {
            get { return DependencyResolver.Current.GetService<TicketDeskUserManager>(); }
        }

        public TicketManager TicketManager
        {
            get { return DependencyResolver.Current.GetService<TicketManager>(); }
        }

        public async Task<PagedList.IPagedList<Ticket>> ListTicketsAsync(int pageIndex, TdDomainContext context , string listName, int? customPageSize = null, bool isTaskRunning = false)
        {
            var filterColumns = (CurrentListSetting != null && CurrentListSetting.FilterColumns != null)
                ? CurrentListSetting.FilterColumns.ToList()
                : new List<UserTicketListFilterColumn>();
            var userId = context.SecurityProvider.CurrentUserId;
            var effectiveProjectIds = await GetEffectiveProjectIdsAsync(context, userId);

            if (effectiveProjectIds.Count == 1)
            {
                filterColumns.Add(new UserTicketListFilterColumn("ProjectId", true, effectiveProjectIds[0]));
            }

            DisplayProjects = context.Projects.Count() > 1;


            var sortColumns = (CurrentListSetting != null && CurrentListSetting.SortColumns != null)
                ? CurrentListSetting.SortColumns.ToList()
                : new List<UserTicketListSortColumn>();
            var pageSize = customPageSize ?? ((CurrentListSetting != null && CurrentListSetting.ItemsPerPage > 0) ? CurrentListSetting.ItemsPerPage : 12);
            var query = context.GetObjectQueryFor(context.Tickets);

            query = filterColumns.ApplyToQuery(query);
            query = sortColumns.ApplyToQuery(query);


            IQueryable<Ticket> finalQuery = query;
            if (effectiveProjectIds.Count > 0)
            {
                finalQuery = finalQuery.Where(t => effectiveProjectIds.Contains(t.ProjectId));
            }
            //return await finalQuery.ToPagedListAsync(pageIndex, pageSize);

            #region Store Procedure call

            var sortcols = (CurrentListSetting != null && CurrentListSetting.SortColumns != null)
                ? CurrentListSetting.SortColumns.Select(x => new SortColumn() { ColumnName = x.ColumnName, SortDirection = Convert.ToString(x.SortDirection) }).ToList()
                : new List<SortColumn>();
            var filtercols = (CurrentListSetting != null && CurrentListSetting.FilterColumns != null)
                ? CurrentListSetting.FilterColumns.Select(x => new FilterColumn()
                {
                    ColumnName = x.ColumnName,
                    ColumnValue = Convert.ToString(x.ColumnValue),
                    Operator = (x.UseEqualityComparison.HasValue && !x.UseEqualityComparison.Value) ? "!=" : "="
                }).ToList()
                : new List<FilterColumn>();

            // For the unassigned tab only: remove the AssignedTo filter column from filtercols.
            // The AssignedTo filter has null value for this tab, which Convert.ToString converts to ""
            // and GetFilterTable skips (IsNullOrEmpty check). The direct injection in GetFilterTable
            // handles it instead. assignedtome and mytickets are left untouched — they have real userId
            // values and flow through the filter loop correctly.
            if (string.Equals(listName, "unassigned", StringComparison.OrdinalIgnoreCase))
            {
                filtercols.RemoveAll(f => f.ColumnName.Equals("AssignedTo", StringComparison.OrdinalIgnoreCase)
                                       || f.ColumnName.Equals("Tickets.AssignedTo", StringComparison.OrdinalIgnoreCase));
            }

            if (effectiveProjectIds.Count == 1)
            {
                filtercols.Add(new FilterColumn() { ColumnName = "Tickets.ProjectId", ColumnValue = Convert.ToString(effectiveProjectIds[0]) });
            }
            else if (effectiveProjectIds.Count > 1)
            {
                filtercols.Add(new FilterColumn() { ColumnName = "Tickets.ProjectId", ColumnValue = string.Join(",", effectiveProjectIds), Operator = "IN" });
            }

            // Running Task filter: when enabled on opentickets tab, filter Tickets.TicketId to running tasks
            if (isTaskRunning && (string.Equals(listName, "opentickets", StringComparison.OrdinalIgnoreCase) || string.Equals(listName, "opentickets_kanban", StringComparison.OrdinalIgnoreCase)))
            {
                var runningTicketIds = await context.TaskRuns
                    .Where(r => r.Status == "Running")
                    .Select(r => r.TicketId)
                    .Distinct()
                    .ToListAsync();

                if (runningTicketIds.Count == 1)
                {
                    filtercols.Add(new FilterColumn() { ColumnName = "Tickets.TicketId", ColumnValue = Convert.ToString(runningTicketIds[0]), Operator = "=" });
                }
                else if (runningTicketIds.Count > 1)
                {
                    filtercols.Add(new FilterColumn() { ColumnName = "Tickets.TicketId", ColumnValue = string.Join(",", runningTicketIds), Operator = "IN" });
                }
                else
                {
                    filtercols.Add(new FilterColumn() { ColumnName = "Tickets.TicketId", ColumnValue = "-1", Operator = "=" });
                }
            }

            var _tickets = await TicketManager.GetTicketsAsync(new Domain.Model.ViewModel.TicketSearchRequest()
            {
                FilterColumns = filtercols,
                PageNumber = pageIndex,
                PageSize = pageSize,
                SortColumns = sortcols,
                UserId = context.SecurityProvider.CurrentUserId ,
                listName = listName
            }, log);
            log.Info("Sp GetTicketsAsync  ListName [" + CurrentListSetting.ListName + "] ~ [" + CurrentListSetting.ListDisplayName + "] Record count :" + _tickets.Items.Count());
            //return await _tickets.Items.ToPagedListAsync(pageIndex, pageSize);
            return _tickets.Items.ToPagedList(_tickets.TotalCount, pageIndex, pageSize);
            #endregion

            //return await query.ToPagedListAsync(pageIndex, pageSize);
        }

        /// <summary>
        /// Returns the project IDs the given user is allowed to see, based on
        /// their role -> project mappings (usp_GetRoleCategoryProject). This is
        /// the same lookup used by NavigationController to build the project
        /// dropdown, duplicated here so this file has no extra dependencies.
        /// </summary>
        private static List<int> GetAllowedProjectIds(string userId)
        {
            var userManager = DependencyResolver.Current.GetService<TicketDeskUserManager>();
            var roleManager = DependencyResolver.Current.GetService<RoleManager<TicketDeskRole>>();

            var roleNames = AsyncHelper.RunSync(() => userManager.GetRolesAsync(userId));

            var roleIds = new List<string>();
            foreach (var roleName in roleNames)
            {
                var role = AsyncHelper.RunSync(() => roleManager.FindByNameAsync(roleName));
                if (role != null)
                {
                    roleIds.Add(role.Id);
                }
            }

            var allowedProjectIds = new List<int>();
            string connectionString = ConfigurationManager.ConnectionStrings["TicketDesk"].ConnectionString;

            using (var con = new SqlConnection(connectionString))
            {
                con.Open();
                foreach (var roleId in roleIds)
                {
                    using (var cmd = new SqlCommand("usp_GetRoleCategoryProject", con))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;
                        cmd.Parameters.AddWithValue("@RoleId", roleId);
                        using (var dr = cmd.ExecuteReader())
                        {
                            while (dr.Read())
                            {
                                string projectsCsv = dr["ProjectId"] as string ?? "";
                                var ids = projectsCsv
                                    .Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                                   // .Select(s => int.Parse(s.Trim()));
                                   .Select(s => { int id; return int.TryParse(s.Trim(), out id) ? (int?)id : null; }).Where(id => id.HasValue).Select(id => id.Value);
                                allowedProjectIds.AddRange(ids);
                            }
                        }
                    }
                }
            }

            return allowedProjectIds.Distinct().ToList();
        }


        /// <summary>
        /// Gets or (private) sets the filter bar model.
        /// </summary>
        /// <value>The filter bar.</value>
        public FilterBarViewModel FilterBar
        {
            get { return _filterBar ?? (_filterBar = new FilterBarViewModel(CurrentListSetting, SelectedProjectIds)); }
        }


        /// <summary>
        /// Gets or (private) sets the list of tickets for the view.
        /// </summary>
        /// <value>The tickets.</value>
        public PagedList.IPagedList<Ticket> Tickets { get; set; }

        public IEnumerable<Ticket> KanbanTickets { get; set; }

        public UserTicketListSetting CurrentListSetting { get; private set; }

        public IOrderedEnumerable<UserTicketListSetting> UserListSettings { get; private set; }

        public List<Project> AllowedProjects { get; set; }

        public List<int> SelectedProjectIds { get; set; }

        public bool IsAllProjectsSelected { get; set; }

        public bool IsTaskRunning { get; set; }

        public string SelectedProjectsTitle { get; set; }
        public SelectList GetCategoryList()
        {
            var security = DependencyResolver.Current.GetService<TicketDeskContextSecurityProvider>();
            var identityContext = DependencyResolver.Current.GetService<TdIdentityContext>();
            var domainContext = DependencyResolver.Current.GetService<TdDomainContext>();

            string userId = security.CurrentUserId;

            var roleIds = identityContext.Users
                            .Where(u => u.Id == userId)
                            .SelectMany(u => u.Roles)
                            .Select(r => r.RoleId)
                            .ToList();

            var mappings = domainContext.RoleCategoryProjectMappings
                            .Where(x => roleIds.Contains(x.RoleId))
                            .ToList();

            var list = new List<SelectListItem>();

            foreach (var mapping in mappings)
            {
                if (string.IsNullOrWhiteSpace(mapping.CategoryName))
                {
                    continue;
                }

                foreach (var category in mapping.CategoryName.Split(','))
                {
                    var catValue = category.Trim();
                    if (!list.Any(x => x.Value == catValue))
                    {
                        list.Add(new SelectListItem { Value = catValue, Text = catValue });
                    }
                }
            }

            return new SelectList(list.OrderBy(x => x.Text), "Value", "Text");
        }
    }
}