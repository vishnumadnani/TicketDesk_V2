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

using System.Collections.Generic;
using System.Linq;
using System.Data.Entity;
using System.Threading.Tasks;
using System.Web.Mvc;
using Microsoft.AspNet.Identity;
using TicketDesk.Domain;
using TicketDesk.Domain.Model;
using TicketDesk.Search.Common;
using TicketDesk.Localization.Controllers;
using TicketDesk.Web.Client.Infrastructure.Filters;
using TicketDesk.Web.Identity;

namespace TicketDesk.Web.Client.Controllers
{
    [VgAuthorization]
    [RoutePrefix("search")]
    [Route("{action=index")]
    //[TdAuthorize(Roles = "TdInternalUsers,TdHelpDeskUsers,TdAdministrators,TdDeveloper")]
    public class SearchController : Controller
    {
        private TdDomainContext Context { get; set; }
        public SearchController(TdDomainContext context)
        {
            Context = context;
        }

        [Route("")]
        [Route("{term}")]
        [HttpGet]
        public async Task<ActionResult> Index(string term)
        {
            if (string.IsNullOrWhiteSpace(term))
            {
                term = Request.Params["term"] ?? "";
            }

            if (!string.IsNullOrWhiteSpace(term))
            {
                var query = GetSearchTicketsQuery(term);
                var model = await query.OrderByDescending(t => t.LastUpdateDate).ToListAsync();
                return View(model);
            }

            return View(new List<Ticket>());
        }

        [Route("quick")]
        [HttpGet]
        public async Task<JsonResult> QuickSearch(string term)
        {
            if (string.IsNullOrWhiteSpace(term))
            {
                var baseQuery = GetSearchTicketsQuery(null);
                var recentList = await baseQuery
                    .OrderByDescending(t => t.LastUpdateDate)
                    .Take(5)
                    .ToListAsync();

                var recentResults = recentList.Select(t => new
                {
                    id = t.TicketId,
                    title = t.Title,
                    project = t.Project != null ? t.Project.ProjectName : "",
                    status = t.TicketStatus.ToString(),
                    lastActivity = t.LastUpdateDate.ToString("dd MMM hh:mm tt")
                });

                return Json(new { success = true, isRecent = true, tickets = recentResults }, JsonRequestBehavior.AllowGet);
            }

            var matchingList = await GetSearchTicketsQuery(term)
                .OrderByDescending(t => t.LastUpdateDate)
                .Take(12)
                .ToListAsync();

            var results = matchingList.Select(t => new
            {
                id = t.TicketId,
                title = t.Title,
                project = t.Project != null ? t.Project.ProjectName : "",
                status = t.TicketStatus.ToString(),
                lastActivity = t.LastUpdateDate.ToString("dd MMM hh:mm tt")
            });

            return Json(new { success = true, isRecent = false, tickets = results }, JsonRequestBehavior.AllowGet);
        }

        private IQueryable<Ticket> GetSearchTicketsQuery(string term)
        {
            var currentUserId = User.Identity.GetUserId();
            bool isAdmin = User.IsInRole("TdAdministrators") || User.IsInRole("Admin");

            IQueryable<Ticket> baseQuery = Context.Tickets.Include(t => t.Project);
            if (!isAdmin && !string.IsNullOrEmpty(currentUserId))
            {
                var tdAccountManager = DependencyResolver.Current.GetService<TicketDeskAccountManager>();
                bool canViewUnassigned = tdAccountManager != null && tdAccountManager.HasPermission(currentUserId, "tickets", "unassigned", true);
                bool canViewClosedHistory = tdAccountManager != null && tdAccountManager.HasPermission(currentUserId, "tickets", "historytickets", true);
                bool canViewHold = tdAccountManager != null && tdAccountManager.HasPermission(currentUserId, "TicketActivity", "Hold", true);
                bool canGetApprovedTask = tdAccountManager != null && tdAccountManager.HasPermission(currentUserId, "TicketActivity", "GetApprovedTask", true);

                var identityContext = DependencyResolver.Current.GetService<TdIdentityContext>();
                var roleIds = identityContext != null ? identityContext.Users
                    .Where(u => u.Id == currentUserId)
                    .SelectMany(u => u.Roles)
                    .Select(r => r.RoleId)
                    .ToList() : new List<string>();

                var allowedProjectIds = new HashSet<int>();
                var allowedCategories = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase);

                if (Context.RoleCategoryProjectMappings != null)
                {
                    var mappings = Context.RoleCategoryProjectMappings
                        .Where(m => roleIds.Contains(m.RoleId))
                        .ToList();

                    foreach (var m in mappings)
                    {
                        if (!string.IsNullOrWhiteSpace(m.ProjectId))
                        {
                            var parts = m.ProjectId.Split(new[] { ',' }, System.StringSplitOptions.RemoveEmptyEntries);
                            foreach (var p in parts)
                            {
                                int pId;
                                if (int.TryParse(p.Trim(), out pId))
                                {
                                    allowedProjectIds.Add(pId);
                                }
                            }
                        }
                        if (!string.IsNullOrWhiteSpace(m.CategoryName))
                        {
                            var cats = m.CategoryName.Split(new[] { ',' }, System.StringSplitOptions.RemoveEmptyEntries);
                            foreach (var c in cats)
                            {
                                if (!string.IsNullOrWhiteSpace(c))
                                {
                                    allowedCategories.Add(c.Trim());
                                }
                            }
                        }
                    }
                }

                // 1. Project Restriction
                if (allowedProjectIds.Count > 0)
                {
                    baseQuery = baseQuery.Where(t => allowedProjectIds.Contains(t.ProjectId));
                }

                // 2. Category Restriction
                if (allowedCategories.Count > 0)
                {
                    baseQuery = baseQuery.Where(t => allowedCategories.Contains(t.Category));
                }

                // 3. Approved Task Restriction
                if (!canGetApprovedTask)
                {
                    baseQuery = baseQuery.Where(t => t.ApprovedTask == true);
                }

                // 4. Scope to user's tickets (Assigned, Owned, Created, Subscribed) or Unassigned (if user has unassigned permission)
                baseQuery = baseQuery.Where(t =>
                    (t.AssignedTo == currentUserId || t.Owner == currentUserId || t.CreatedBy == currentUserId || t.TicketSubscribers.Any(s => s.SubscriberId == currentUserId))
                    || (canViewUnassigned && (t.AssignedTo == null || t.AssignedTo == ""))
                );

                if (!canViewClosedHistory)
                {
                    baseQuery = baseQuery.Where(t => t.TicketStatus != TicketStatus.Closed);
                }
                if (!canViewHold)
                {
                    baseQuery = baseQuery.Where(t => t.TicketStatus != TicketStatus.Hold);
                }
            }

            if (string.IsNullOrWhiteSpace(term))
            {
                return baseQuery;
            }

            term = term.Trim().ToLower();
            int ticketIdSearch = 0;
            string cleanTerm = term.StartsWith("#") ? term.Substring(1).Trim() : term;
            bool isNumber = int.TryParse(cleanTerm, out ticketIdSearch);

            if (isNumber && ticketIdSearch > 0)
            {
                return baseQuery.Where(t => t.TicketId == ticketIdSearch
                    || (t.Title != null && t.Title.ToLower().Contains(term))
                    || (t.Project != null && t.Project.ProjectName != null && t.Project.ProjectName.ToLower().Contains(term)));
            }
            else
            {
                var keywords = term.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
                IQueryable<Ticket> query = baseQuery;
                foreach (var kw in keywords)
                {
                    var k = kw;
                    query = query.Where(t => (t.Title != null && t.Title.ToLower().Contains(k))
                        || (t.Project != null && t.Project.ProjectName != null && t.Project.ProjectName.ToLower().Contains(k))
                        || (t.Category != null && t.Category.ToLower().Contains(k))
                        || (t.TicketType != null && t.TicketType.ToLower().Contains(k))
                        || (t.Owner != null && t.Owner.ToLower().Contains(k))
                        || (t.AssignedTo != null && t.AssignedTo.ToLower().Contains(k))
                        || (t.Details != null && t.Details.ToLower().Contains(k)));
                }
                return query;
            }
        }
    }
}