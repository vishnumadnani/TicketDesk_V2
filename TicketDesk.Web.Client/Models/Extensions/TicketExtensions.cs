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
using System.Globalization;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using Ganss.Xss;
using TicketDesk.IO;
using TicketDesk.Search.Common;
using TicketDesk.Web.Client;
using TicketDesk.Web.Client.Models;
using TicketDesk.Web.Identity;
using TicketDesk.Web.Identity.Model;
using TicketDesk.Localization.Models;


namespace TicketDesk.Domain.Model
{
    public static class TicketExtensions
    {
        public static IEnumerable<SearchIndexItem> ToSeachIndexItems(this IEnumerable<Ticket> tickets)
        {
            return tickets.Select(t => new SearchIndexItem
            {
                Id = t.TicketId,
                ProjectId = t.ProjectId,
                Title = t.Title,
                Details = t.Details,
                Status = t.TicketStatus.ToString(),
                LastUpdateDate = t.LastUpdateDate,
                Tags = string.IsNullOrEmpty(t.TagList) ? new string[] { } : t.TagList.Split(','),
                //not null comments only, otherwise we end up indexing empty array item, or blowing up azure required field
                Events = t.TicketEvents.Where(c => !string.IsNullOrEmpty(c.Comment)).Select(c => c.Comment).ToArray()
            });
        }

        public static UserDisplayInfo GetAssignedToInfo(this Ticket ticket)
        {
            return GetUserInfo(ticket.AssignedTo);
        }

        public static UserDisplayInfo GetCreatedByInfo(this Ticket ticket)
        {
            return GetUserInfo(ticket.CreatedBy);
        }

        public static UserDisplayInfo GetOwnerInfo(this Ticket ticket)
        {
            return GetUserInfo(ticket.Owner);
        }

        public static string GetProjectPrefix(this Ticket ticket)
        {
            if (ticket == null) return "KIR";
            string projName = !string.IsNullOrWhiteSpace(ticket.ProjectName)
                ? ticket.ProjectName
                : (ticket.Project != null ? ticket.Project.ProjectName : string.Empty);

            return FormatProjectPrefix(projName);
        }

        public static string FormatProjectPrefix(string projectName)
        {
            if (string.IsNullOrWhiteSpace(projectName) || projectName.Trim() == "-")
            {
                return "KIR";
            }

            string trimmed = projectName.Trim();
            if (trimmed.Equals("Kira.com", StringComparison.OrdinalIgnoreCase))
            {
                return "KIR";
            }

            var parts = trimmed.Split(new char[] { '-', '_', '.', ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length > 0 && !string.IsNullOrWhiteSpace(parts[0]))
            {
                return parts[0].Trim();
            }

            return trimmed;
        }

        public static string GetFormattedTicketId(this Ticket ticket, bool padWithZeros = false)
        {
            if (ticket == null) return string.Empty;
            string idStr = padWithZeros ? ticket.TicketId.ToString("D3") : ticket.TicketId.ToString();
            return string.Format("#{0}", idStr);
        }

        public static UserDisplayInfo GetLastUpdatedByInfo(this Ticket ticket)
        {
            return GetUserInfo(ticket.LastUpdateBy);
        }

        public static UserDisplayInfo GetCurrentStatusSetByInfo(this Ticket ticket)
        {
            return GetUserInfo(ticket.CurrentStatusSetBy);
        }

        public static UserDisplayInfo GetUserInfo(string userId)
        {
            var userManager = DependencyResolver.Current.GetService<TicketDeskUserManager>();
            return userManager.GetUserInfo(userId);
        }

        public static HtmlString HtmlDetails(this Ticket ticket)
        {
            var content = (ticket.IsHtml) ? ticket.Details : ticket.Details.HtmlFromMarkdown();
            var san = new HtmlSanitizer();
            san.AllowedTags.Add("img");
            san.AllowedAttributes.Add("src");
            san.AllowedAttributes.Add("style");
            san.AllowedAttributes.Add("class");
            san.AllowedAttributes.Add("alt");
            san.AllowedSchemes.Add("data");
            san.AllowedSchemes.Add("http");
            san.AllowedSchemes.Add("https");
            return new HtmlString(san.Sanitize(content));
        }

        //TODO: Added By Vishnu new logic in GetCategoryList 18-07-2026
        public static SelectList GetCategoryList(this Ticket ticket)
        {
            var security = DependencyResolver.Current.GetService<TicketDeskContextSecurityProvider>();
            var identityContext = DependencyResolver.Current.GetService<TdIdentityContext>();
            var domainContext = DependencyResolver.Current.GetService<TdDomainContext>();

            string userId = security.CurrentUserId;

            // Current user ke RoleIds
            var roleIds = identityContext.Users
                            .Where(u => u.Id == userId)
                            .SelectMany(u => u.Roles)
                            .Select(r => r.RoleId)
                            .ToList();

            // User ke sabhi role mappings
            var mappings = domainContext.RoleCategoryProjectMappings
                            .Where(x => roleIds.Contains(x.RoleId))
                            .ToList();

            var list = new List<SelectListItem>();

            foreach (var mapping in mappings)
            {
                if (string.IsNullOrWhiteSpace(mapping.CategoryName))
                    continue;

                var categories = mapping.CategoryName.Split(',');

                foreach (var category in categories)
                {
                    var value = category.Trim();

                    if (!list.Any(x => x.Value == value))
                    {
                        list.Add(new SelectListItem
                        {
                            Value = value,
                            Text = value
                        });
                    }
                }
            }

            return new SelectList(
                list.OrderBy(x => x.Text),
                "Value",
                "Text",
                ticket.Category);
        }

        //TODO: Added By Vishnu new logic in GetProjectList 18-07-2026
        public static SelectList GetProjectList(this Ticket ticket, int? selectedProject)
        {
            var security = DependencyResolver.Current.GetService<TicketDeskContextSecurityProvider>();
            var identityContext = DependencyResolver.Current.GetService<TdIdentityContext>();
            var domainContext = DependencyResolver.Current.GetService<TdDomainContext>();

            string userId = security.CurrentUserId;

            // 1. Get current logged-in user's RoleIds
            var roleIds = identityContext.Users
                            .Where(u => u.Id == userId)
                            .SelectMany(u => u.Roles)
                            .Select(r => r.RoleId)
                            .ToList();

            // 2. Get raw CSV ProjectId strings for user's roles
            var projectCsvs = domainContext.RoleCategoryProjectMappings
                            .Where(x => roleIds.Contains(x.RoleId))
                            .Select(x => x.ProjectId)
                            .ToList();

            // 3. Extract unique, clean Project IDs (case-insensitive & whitespace trimmed)
            var mappedProjectIds = projectCsvs
                            .Where(csv => !string.IsNullOrWhiteSpace(csv))
                            .SelectMany(csv => csv.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
                            .Select(id => id.Trim())
                            .Distinct(StringComparer.OrdinalIgnoreCase)
                            .ToList();

            // 4. Fetch actual Projects from the database using the unique mapped IDs
            var projects = domainContext.Projects
                            .ToList()
                            .Where(p => mappedProjectIds.Contains(p.ProjectId.ToString(), StringComparer.OrdinalIgnoreCase))
                            .OrderBy(p => p.ProjectName)
                            .ToList();

            int? effectiveSelectedProject = (selectedProject.HasValue && selectedProject.Value > 0)
                ? selectedProject.Value
                : (ticket.ProjectId > 0 ? (int?)ticket.ProjectId : null);

            if (!effectiveSelectedProject.HasValue || effectiveSelectedProject.Value <= 0)
            {
                try
                {
                    var userSettingsManager = domainContext.UserSettingsManager;
                    var selectedProjectIds = AsyncHelper.RunSync(() => userSettingsManager.GetUserSelectedProjectIdsAsync(domainContext, userId));
                    if (selectedProjectIds != null && selectedProjectIds.Count == 1 && selectedProjectIds[0] > 0)
                    {
                        effectiveSelectedProject = selectedProjectIds[0];
                    }
                }
                catch { }
            }

            if (!effectiveSelectedProject.HasValue && projects.Count == 1)
            {
                effectiveSelectedProject = projects[0].ProjectId;
            }

            return new SelectList(projects, "ProjectId", "ProjectName", effectiveSelectedProject);
        }

        //TODO: Added By Vishnu new logic in GetTicketTypeList 21-07-2026
        public static SelectList GetTicketTypeList(this Ticket ticket)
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
                if (string.IsNullOrWhiteSpace(mapping.TicketType))
                    continue;

                var ticketTypes = mapping.TicketType.Split(',');

                foreach (var tt in ticketTypes)
                {
                    var value = tt.Trim();

                    if (!list.Any(x => x.Value.Equals(value, StringComparison.OrdinalIgnoreCase)))
                    {
                        list.Add(new SelectListItem
                        {
                            Value = value,
                            Text = value
                        });
                    }
                }
            }

            if (!list.Any())
            {
                return domainContext.TicketDeskSettings.GetTicketTypeList(true, ticket.TicketType);
            }

            return new SelectList(
                list.OrderBy(x => x.Text),
                "Value",
                "Text",
                ticket.TicketType);
        }


        //TODO: Added By Vishnu new logic in GetPriorityList 21-07-2026
        public static SelectList GetPriorityList(this Ticket ticket)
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
                if (string.IsNullOrWhiteSpace(mapping.Priority))
                    continue;

                var priorities = mapping.Priority.Split(',');

                foreach (var p in priorities)
                {
                    var value = p.Trim();
                    if (string.IsNullOrWhiteSpace(value)
                           || value.Equals(Strings.SelectList_DefaultItem, StringComparison.OrdinalIgnoreCase)
                           || value.StartsWith("--"))
                    {
                        continue;
                    }
                    if (!list.Any(x => x.Value.Equals(value, StringComparison.OrdinalIgnoreCase)))
                    {
                        list.Add(new SelectListItem
                        {
                            Value = value,
                            Text = value
                        });
                    }
                }
            }

            if (!list.Any())
            {
                return domainContext.TicketDeskSettings.GetPriorityList(true, ticket.Priority);
            }

            return new SelectList(
                list.OrderBy(x => x.Text),
                "Value",
                "Text",
                ticket.Priority);
        }

   

        public static SelectList GetOwnersList(this Ticket ticket, bool excludeCurrentUser = false, bool excludeCurrentOwner = false)
        {
            var roleManager = DependencyResolver.Current.GetService<TicketDeskRoleManager>();
            var userManager = DependencyResolver.Current.GetService<TicketDeskUserManager>();
            var sec = DependencyResolver.Current.GetService<TicketDeskContextSecurityProvider>();
            IEnumerable<TicketDeskUser> all = roleManager.GetTdInternalUsers(userManager);
            if (excludeCurrentUser)
            {
                all = all.Where(u => u.Id != sec.CurrentUserId);
            }
            if (excludeCurrentOwner)
            {
                all = all.Where(u => u.Id != ticket.Owner);
            }
            return all.ToUserSelectList(false, ticket.Owner);
        }


        public static SelectList GetAssignedToList(this Ticket ticket, bool excludeCurrentUser = false, bool excludeCurrentAssignedTo = false, bool includeEmptyText = true)
        {
            var roleManager = DependencyResolver.Current.GetService<TicketDeskRoleManager>();
            var userManager = DependencyResolver.Current.GetService<TicketDeskUserManager>();
            var sec = DependencyResolver.Current.GetService<TicketDeskContextSecurityProvider>();
            IEnumerable<TicketDeskUser> all = roleManager.GetTdHelpDeskUsers(userManager);
            var context = DependencyResolver.Current.GetService<TdDomainContext>();
            // --- filter by project (single combined query) ---
            var projectId = ticket.ProjectId;

            var allowedUserIds = context.Database
            .SqlQuery<string>(@"
            select DISTINCT UserId from IdentityUserRoles where RoleId in ( 
            SELECT DISTINCT m.RoleId
            FROM [dbo].[RoleCategoryProjectMapping] m
            CROSS APPLY STRING_SPLIT(m.ProjectId, ',') s
            WHERE TRY_CAST(TRIM(s.value) AS INT)  = @projectId ) ",
                new System.Data.SqlClient.SqlParameter("@projectId", projectId))
                .ToList();
            all = all.Where(u => allowedUserIds.Contains(u.Id));
            if (excludeCurrentUser)
            {
                all = all.Where(u => u.Id != sec.CurrentUserId);
            }
            if (excludeCurrentAssignedTo)
            {
                all = all.Where(u => u.Id != ticket.AssignedTo);
            }
            return includeEmptyText ? all.ToUserSelectList(ticket.AssignedTo, Strings.AssignedTo_Unassigned) : all.ToUserSelectList(false, ticket.AssignedTo);
        }

        public static bool AllowEditTags(this Ticket ticket)
        {
            //TODO: is this the best place to put this check?
            var context = DependencyResolver.Current.GetService<TdDomainContext>();
            return context.SecurityProvider.IsTdHelpDeskUser || context.TicketDeskSettings.Permissions.AllowInternalUsersToEditTags;
        }

        public static bool AllowSetOwner(this Ticket ticket)
        {
            //TODO: is this the best place to put this check? Is this one even worth the extension?
            var context = DependencyResolver.Current.GetService<TdDomainContext>();
            return (context.SecurityProvider.IsTdInternalUser && context.TicketDeskSettings.Permissions.AllowInternalUsersToSetOwner) || (context.SecurityProvider.IsTdHelpDeskUser || context.SecurityProvider.IsTdAdministrator);
        }

        public static bool AllowSetAssigned(this Ticket ticket)
        {
            //TODO: is this the best place to put this check? Is this one even worth the extension?
            var context = DependencyResolver.Current.GetService<TdDomainContext>();
            return (context.SecurityProvider.IsTdInternalUser && context.TicketDeskSettings.Permissions.AllowInternalUsersToSetAssigned) || (context.SecurityProvider.IsTdHelpDeskUser || context.SecurityProvider.IsTdAdministrator);

        }

        public static bool AllowEditPriorityList(this Ticket ticket)
        {
            //TODO: is this the best place to put this check?
            var context = DependencyResolver.Current.GetService<TdDomainContext>();
            return (context.SecurityProvider.IsTdAdministrator || context.SecurityProvider.IsTdHelpDeskUser) || (context.SecurityProvider.IsTdInternalUser &&  context.TicketDeskSettings.Permissions.AllowInternalUsersToEditPriority);
        }


        public static bool AllowForTicketDeskAdmin(this Ticket ticket)
        {
            var context = DependencyResolver.Current.GetService<TdDomainContext>();
            return (context.SecurityProvider.IsTdAdministrator);
        }


        /// <summary>
        /// Commits any pending attachments for the ticket in the file store.
        /// </summary>
        /// <param name="ticket">The ticket.</param>
        /// <param name="tempId">The temporary identifier for pending attachments.</param>
        /// <returns>IEnumerable&lt;System.String&gt;. The list of filenames for all attachments saved</returns>
        public static IEnumerable<string> CommitPendingAttachments(this Ticket ticket, Guid tempId)
        {
            var attachments = TicketDeskFileStore.ListAttachmentInfo(tempId.ToString(), true).ToArray();
            foreach (var attachment in attachments)
            {
                TicketDeskFileStore.MoveFile(
                    attachment.Name,
                    tempId.ToString(),
                    ticket.TicketId.ToString(CultureInfo.InvariantCulture),
                    true,
                    false);
            }
            return attachments.Select(a => a.Name);
        }
    }

}