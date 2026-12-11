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
using System.Linq;
using System.Web;
using System.Web.Mvc;
using Microsoft.AspNet.Identity;
using TicketDesk.Domain.Model;
using TicketDesk.Domain;
using TicketDesk.Web.Identity;
using TicketDesk.Web.Identity.Model;
using TicketDesk.Localization.Models;

namespace TicketDesk.Web.Client.Models
{
    public class FilterBarViewModel
    {
        private UserTicketListSetting CurrentListSetting { get; set; }
        private TicketDeskRoleManager RoleManager { get; set; }
        private TicketDeskUserManager UserManager { get; set; }
        public List<int> SelectedProjectIds { get; set; } // <-- New Add karein

        public FilterBarViewModel(UserTicketListSetting currentListSetting, List<int> selectedProjectIds = null)
        {
            CurrentListSetting = currentListSetting;
            SelectedProjectIds = selectedProjectIds ?? new List<int>();
            RoleManager = DependencyResolver.Current.GetService<TicketDeskRoleManager>();
            UserManager = DependencyResolver.Current.GetService<TicketDeskUserManager>();
        }


        //TODO: Refactor all selectlists here to use the select list extensions B

        public SelectList ItemsPerPageSelectList
        {
            get
            {
                var currentItemsPerPage = CurrentListSetting != null && CurrentListSetting.ItemsPerPage > 0 
                    ? CurrentListSetting.ItemsPerPage 
                    : 12;

                var options = new List<SelectListItem>
                {
                    new SelectListItem { Text = "10", Value = "10" },
                    new SelectListItem { Text = "12", Value = "12" },
                    new SelectListItem { Text = "20", Value = "20" },
                    new SelectListItem { Text = "24", Value = "24" },
                    new SelectListItem { Text = "36", Value = "36" },
                    new SelectListItem { Text = "48", Value = "48" },
                    new SelectListItem { Text = "50", Value = "50" },
                    new SelectListItem { Text = "60", Value = "60" },
                    new SelectListItem { Text = "100", Value = "100" },
                    new SelectListItem { Text = "200", Value = "200" },
                    new SelectListItem { Text = "500", Value = "500" },
                    new SelectListItem { Text = "All", Value = "10000" }
                };

                // TODO: Added By Vishnu 29-10-2026 - Prevent arbitrary/large page sizes (e.g. 1000000 from reports) from injecting into dropdown
                var curStr = currentItemsPerPage.ToString();
                if (currentItemsPerPage >= 10000)
                {
                    curStr = "10000";
                }
                else if (!options.Any(o => o.Value == curStr))
                {
                    // Only add custom page size if within a realistic pagination range (<= 500)
                    if (currentItemsPerPage <= 500)
                    {
                        options.Add(new SelectListItem { Text = curStr, Value = curStr });
                        options = options.OrderBy(o => int.TryParse(o.Value, out int v) ? v : 99999).ToList();
                    }
                    else
                    {
                        curStr = "12";
                    }
                }

                foreach (var opt in options)
                {
                    if (opt.Value == curStr)
                    {
                        opt.Selected = true;
                    }
                }

                return new SelectList(options, "Value", "Text", curStr);
            }
        }

        public SelectList TicketStatusSelectList
        {
            get
            {
                string selectedStatus = "Any";
                var fColumn = CurrentListSetting.FilterColumns.SingleOrDefault(fc => fc.ColumnName == "TicketStatus");
                if (fColumn != null && fColumn.ColumnValue != null)
                {
                    selectedStatus = fColumn.ColumnValue.ToString();
                }

                var listName = (CurrentListSetting != null ? CurrentListSetting.ListName : "").ToLower();
                bool isOpenTab = listName == "unassigned" || listName == "assignedtome" || listName == "mytickets" || listName == "opentickets" || listName == "all";

                var items = new List<object>
                {
                    new { Text = "All Status", Value = "Any" },
                    new { Text = Strings.TicketStatus_Active, Value = "Active" },
                    new { Text = Strings.TicketStatus_MoreInfo, Value = "MoreInfo" },
                    new { Text = Strings.TicketStatus_Resolved, Value = "Resolved" }
                };

                if (!isOpenTab)
                {
                    items.Add(new { Text = Strings.TicketStatus_Closed, Value = "Closed" });
                    items.Add(new { Text = Strings.TicketStatus_Hold, Value = "Hold" });
                }

                return new SelectList(
                    items,
                    "Value",
                    "Text",
                    selectedStatus
                );
            }
        }


        public Dictionary<string, object> OwnerFilterHtmlAttributes
        {
            get
            {
                var isOwnerFilterDisabled = CurrentListSetting.DisabledFilterColumnNames.Contains("Owner");
                var cVal = String.Format("postback{0} form-control", (isOwnerFilterDisabled) ? " disabled" : string.Empty);
                var ownerHtmlAttributes = new Dictionary<string, object> { { "Class", cVal } };
                if (isOwnerFilterDisabled)
                {
                    ownerHtmlAttributes.Add("Disabled", true);
                }
                return ownerHtmlAttributes;
            }
        }

       

        public SelectList SubmittersSelectList
        {
            get
            {
                string selectedUserName = "anyone";
                var fColumn = CurrentListSetting.FilterColumns.SingleOrDefault(fc => fc.ColumnName == "Owner");
                if (fColumn != null)
                {
                    selectedUserName = fColumn.ColumnValue.ToString();
                }
               
                var lusers = GetUsersInRole("TdInternalUsers");
                lusers.Insert(0, new UserItem { Name = "anyone", DisplayName = Strings.AssignedTo_Anyone });

                return new SelectList(lusers, "Name", "DisplayName", selectedUserName);
            }
        }

       

        public SelectList AssignedToSelectList
        {
            get
            {
                string selectedUserName = "anyone";
                var fColumn = CurrentListSetting.FilterColumns.SingleOrDefault(fc => fc.ColumnName == "AssignedTo");
                if (fColumn != null)
                {
                    //when filter for column exists, but the value is null it means the selection was unassigned
                    selectedUserName = (fColumn.ColumnValue ?? "unassigned").ToString();
                        //(string.IsNullOrEmpty(fColumn.ColumnValue.ToString())) ? "unassigned" : fColumn.ColumnValue.ToString();
                }

                var lusers = GetUsersInRole("TdHelpDeskUsers");
                lusers.Insert(0, new UserItem { Name = "anyone", DisplayName = Strings.AssignedTo_Anyone });
                lusers.Insert(1, new UserItem { Name = "unassigned", DisplayName = Strings.AssignedTo_Unassigned });

                return new SelectList(lusers, "Name", "DisplayName", selectedUserName);
            }
        }

        public Dictionary<string, object> AssignedFilterHtmlAttributes
        {
            get
            {
                var isAssignedToFilterDisabled = CurrentListSetting.DisabledFilterColumnNames.Contains("AssignedTo");
                var cVal = String.Format("postback{0} form-control", (isAssignedToFilterDisabled) ? " disabled" : string.Empty);
                var assignedHtmlAttributes = new Dictionary<string, object> { { "Class", cVal } };
                if (isAssignedToFilterDisabled)
                {
                    assignedHtmlAttributes.Add("Disabled", true);
                }
                return assignedHtmlAttributes;
                
            }
        }

        public List<string> SelectedTicketStatuses
        {
            get
            {
                var selected = new List<string>();
                var fColumn = CurrentListSetting.FilterColumns.SingleOrDefault(fc => fc.ColumnName == "TicketStatus");
                if (fColumn != null && fColumn.ColumnValue != null)
                {
                    var valStr = fColumn.ColumnValue.ToString();
                    if (!string.IsNullOrWhiteSpace(valStr))
                    {
                        selected = valStr.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                                         .Select(s => s.Trim())
                                         .ToList();
                    }
                }

                if (selected.Count == 0)
                {
                    selected.Add("Any");
                }
                return selected;
            }
        }

        public List<string> SelectedOwners
        {
            get
            {
                var selected = new List<string>();
                var fColumn = CurrentListSetting.FilterColumns.SingleOrDefault(fc => fc.ColumnName == "Owner");
                if (fColumn != null && fColumn.ColumnValue != null)
                {
                    selected = fColumn.ColumnValue.ToString().Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries).Select(s => s.Trim()).ToList();
                }
                if (selected.Count == 0)
                {
                    selected.Add("anyone");
                }
                return selected;
            }
        }

        public List<string> SelectedAssignedTos
        {
            get
            {
                var selected = new List<string>();
                var fColumn = CurrentListSetting.FilterColumns.SingleOrDefault(fc => fc.ColumnName == "AssignedTo");
                if (fColumn != null && fColumn.ColumnValue != null)
                {
                    selected = fColumn.ColumnValue.ToString().Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries).Select(s => s.Trim()).ToList();
                }
                if (selected.Count == 0)
                {
                    selected.Add("anyone");
                }
                return selected;
            }
        }

        public List<string> SelectedCategories
        {
            get
            {
                var selected = new List<string>();
                var fColumn = CurrentListSetting.FilterColumns.SingleOrDefault(fc => fc.ColumnName == "category" || fc.ColumnName == "Category");
                if (fColumn != null && fColumn.ColumnValue != null)
                {
                    selected = fColumn.ColumnValue.ToString().Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries).Select(s => s.Trim()).ToList();
                }
                if (selected.Count == 0)
                {
                    selected.Add("ALL");
                }
                return selected;
            }
        }

        public Dictionary<string, object> StatusFilterHtmlAttributes
        {
            get
            {
                var isTicketStatusFilterDisabled = CurrentListSetting.DisabledFilterColumnNames.Contains("TicketStatus");
                var cVal = String.Format("postback{0} form-control", (isTicketStatusFilterDisabled) ? " disabled" : string.Empty);
                var statusHtmlAttributes = new Dictionary<string, object> { { "Class", cVal } };
                if (isTicketStatusFilterDisabled)
                {
                    statusHtmlAttributes.Add("Disabled", true);
                }
                
                return statusHtmlAttributes;
            }
        }

        internal class UserItem
        {
            //TODO: add caching and reuse UserDisplayInfo from UserDisplayInfoCache
            public string Name { get; set; }
            public string DisplayName { get; set; }
        }

        //private List<UserItem> GetUsersInRole(string roleName)
        //{
        //    //TODO: Add caching for this in role manager
        //    var role = RoleManager.FindByName(roleName);
        //    var users = (role != null && role.Users != null && role.Users.Any())
        //        ? role.Users.GetUsersInRole(UserManager).OrderBy(u => u.DisplayName).ToList()
        //        : UserManager.Users.OrderBy(u => u.DisplayName).ToList();

        //    if (!users.Any())
        //    {
        //        users = UserManager.Users.OrderBy(u => u.DisplayName).ToList();
        //    }
        //    try
        //    {
        //        var domainContext = DependencyResolver.Current.GetService<TdDomainContext>();
        //        var projectId = AsyncHelper.RunSync(() => domainContext.UserSettingsManager.GetUserSelectedProjectIdAsync(domainContext));
        //        if (projectId != 0)
        //        {
        //            var projStr = projectId.ToString();
        //            var allowedRoleIds = domainContext.RoleCategoryProjectMappings
        //                .ToList()
        //                .Where(m => !string.IsNullOrEmpty(m.ProjectId) && 
        //                            m.ProjectId.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
        //                                       .Select(p => p.Trim())
        //                                       .Contains(projStr))
        //                .Select(m => m.RoleId)
        //                .Distinct()
        //                .ToList();
        //            if (allowedRoleIds.Count > 0)
        //            {
        //                var identityContext = DependencyResolver.Current.GetService<TdIdentityContext>();
        //                var userIds = users.Select(usr => usr.Id).ToList();
        //                var userRolesMap = identityContext.Users
        //                    .Where(usr => userIds.Contains(usr.Id))
        //                    .Select(usr => new { usr.Id, Roles = usr.Roles.Select(r => r.RoleId) })
        //                    .ToList()
        //                    .ToDictionary(x => x.Id, x => x.Roles.ToList());
        //                var filteredUsers = users
        //                    .Where(usr => userRolesMap.ContainsKey(usr.Id) && 
        //                                  userRolesMap[usr.Id].Any(roleId => allowedRoleIds.Contains(roleId)))
        //                    .ToList();
        //                if (filteredUsers.Count > 0)
        //                {
        //                    users = filteredUsers;
        //                }
        //            }
        //        }
        //    }
        //    catch
        //    {
        //        // Fallback: keep users intact if project role resolution fails
        //    }
        //    return users
        //        .Select(u => new UserItem { Name = u.Id, DisplayName = u.DisplayName })
        //        .ToList();
        //}

        private List<UserItem> GetUsersInRole(string roleName)
        {
            var role = RoleManager.FindByName(roleName);
            var users = (role != null && role.Users != null && role.Users.Any())
                ? role.Users.GetUsersInRole(UserManager).OrderBy(u => u.DisplayName).ToList()
                : UserManager.Users.OrderBy(u => u.DisplayName).ToList();

            if (!users.Any())
            {
                users = UserManager.Users.OrderBy(u => u.DisplayName).ToList();
            }
            try
            {
                // 1. Selected projects pata karein
                var effectiveProjectIds = SelectedProjectIds != null && SelectedProjectIds.Any(id => id > 0)
                    ? SelectedProjectIds.Where(id => id > 0).ToList()
                    : new List<int>();

                // Agar SelectedProjectIds empty ho to Session/Cookie se check karein
                if (!effectiveProjectIds.Any() && System.Web.HttpContext.Current != null)
                {
                    var userId = System.Web.HttpContext.Current.User?.Identity?.GetUserId();
                    var key = "TD_SelectedProjectIds_" + (userId ?? "default");
                    string csv = null;
                    if (System.Web.HttpContext.Current.Session != null && System.Web.HttpContext.Current.Session[key] != null)
                    {
                        csv = System.Web.HttpContext.Current.Session[key].ToString();
                    }
                    else if (System.Web.HttpContext.Current.Request.Cookies[key] != null)
                    {
                        csv = System.Web.HttpContext.Current.Request.Cookies[key].Value;
                    }

                    if (!string.IsNullOrWhiteSpace(csv) && csv.Trim() != "0")
                    {
                        effectiveProjectIds = csv.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                            .Select(s => int.TryParse(s.Trim(), out var id) ? id : 0)
                            .Where(id => id > 0)
                            .Distinct()
                            .ToList();
                    }
                }
                // 2. Agar koi specific Project select hai, to SQL Query se users filter karein
                if (effectiveProjectIds.Any())
                {
                    var domainContext = DependencyResolver.Current.GetService<TdDomainContext>();
                    var projCsv = string.Join(",", effectiveProjectIds);

                    var allowedUserIds = domainContext.Database.SqlQuery<string>(@"
                        SELECT DISTINCT UserId 
                        FROM IdentityUserRoles 
                        WHERE RoleId IN (
                            SELECT DISTINCT m.RoleId
                            FROM [dbo].[RoleCategoryProjectMapping] m
                            CROSS APPLY STRING_SPLIT(m.ProjectId, ',') s
                            CROSS APPLY STRING_SPLIT(@projectIds, ',') p
                            WHERE TRY_CAST(TRIM(s.value) AS INT) = TRY_CAST(TRIM(p.value) AS INT)
                    )", new System.Data.SqlClient.SqlParameter("@projectIds", projCsv))
                        .ToList();
                    users = users.Where(u => allowedUserIds.Contains(u.Id)).ToList();
                }
            }
            catch
            {
                // Fallback: Agar koi error aaye to original list rahegi
            }
            return users
                .Select(u => new UserItem { Name = u.Id, DisplayName = u.DisplayName })
                .ToList();
        }

    }
}