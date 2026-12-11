using Microsoft.AspNet.Identity;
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
using TicketDesk.Localization.Controllers;
using TicketDesk.Web.Identity;
using TicketDesk.Web.Identity.Model;

namespace TicketDesk.Web.Client.Controllers
{
    [RoutePrefix("navigation")]
    public class NavigationController : Controller
    {
        public TdDomainContext Context { get; set; }
        public TicketDeskAccountManager tdAccountManager { get; set; }

        public NavigationController(TdDomainContext context)
        {
            Context = context;
            tdAccountManager = DependencyResolver.Current.GetService<TicketDeskAccountManager>();
        }

        [ChildActionOnly]
        [Route("project-menu")]
        public ActionResult ProjectMenu()
        {
            var userId = this.User.Identity.GetUserId();

            var isViewPermission = tdAccountManager.HasPermission(userId, "Navigation", "project-menu", true);
            if (!isViewPermission)
            {
                return new EmptyResult();
            }

            var allowedProjectIds = GetAllowedProjectIds(userId);

            if (allowedProjectIds.Count == 0)
            {
          
                return new EmptyResult();
            }

            var projects = Context.Projects
                .Where(p => allowedProjectIds.Contains(p.ProjectId))
                .OrderBy(p => p.ProjectName)
                .ToList();

            if (projects.Count == 0)
            {
                return new EmptyResult();
            }

            var selectedProjectIds = AsyncHelper.RunSync(() =>
                Context.UserSettingsManager.GetUserSelectedProjectIdsAsync(Context, userId));

            var model = new ProjectMenuViewModel
            {
                Projects = projects,
                SelectedProjectIds = selectedProjectIds
            };

            return PartialView("_ProjectMenu", model);
        }

        [Route("change-project/{projectId:int}")]
        public async Task<ActionResult> ChangeProject(int projectId)
        {
            var userId = Context.SecurityProvider.CurrentUserId;
            var allowedProjectIds = GetAllowedProjectIds(userId);

            bool canSelectAll = projectId == 0 && allowedProjectIds.Count > 1;
            bool isAllowedProject = projectId != 0
                && allowedProjectIds.Contains(projectId)
                && Context.Projects.Any(p => p.ProjectId == projectId);

            if (canSelectAll || isAllowedProject)
            {
                await Context.UserSettingsManager.UpdateUserSelectedProjectAsync(projectId, userId);
                await Context.SaveChangesAsync();
            }
            

            if (Request.UrlReferrer == null)
            {
                return RedirectToAction("Index", "Home");
            }
            return Redirect(Request.UrlReferrer.ToString());
        }

        [Route("change-projects")]
        [HttpPost]
        public async Task<ActionResult> ChangeProjects(string projectIds)
        {
            var userId = this.User.Identity.GetUserId();
            if (string.IsNullOrEmpty(userId))
            {
                userId = Context.SecurityProvider.CurrentUserId;
            }

            await Context.UserSettingsManager.UpdateUserSelectedProjectIdsAsync(projectIds, userId);
            try
            {
                await Context.SaveChangesAsync();
            }
            catch { }

            return Json(new { success = true });
        }

   
        private List<int> GetAllowedProjectIds(string userId)
        {
            var allowedProjectIds = new List<int>();
            if (string.IsNullOrWhiteSpace(userId))
            {
                return allowedProjectIds;
            }

            var userManager = DependencyResolver.Current.GetService<TicketDeskUserManager>();
            var roleManager = DependencyResolver.Current.GetService<RoleManager<TicketDeskRole>>();

            IList<string> roleNames = null;
            try
            {
                roleNames = AsyncHelper.RunSync(() => userManager.GetRolesAsync(userId));
            }
            catch
            {
                return allowedProjectIds;
            }

            if (roleNames == null || !roleNames.Any())
            {
                return allowedProjectIds;
            }

            var roleIds = new List<string>();
            foreach (var roleName in roleNames)
            {
                var role = AsyncHelper.RunSync(() => roleManager.FindByNameAsync(roleName));
                if (role != null)
                {
                    roleIds.Add(role.Id);
                }
            }

            string connectionString = ConfigurationManager.ConnectionStrings["TicketDesk"].ConnectionString;

            using (SqlConnection con = new SqlConnection(connectionString))
            {
                con.Open();
                foreach (var roleId in roleIds)
                {
                    using (SqlCommand cmd = new SqlCommand("usp_GetRoleCategoryProject", con))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;
                        cmd.Parameters.AddWithValue("@RoleId", roleId);
                        using (SqlDataReader dr = cmd.ExecuteReader())
                        {
                            while (dr.Read())
                            {
                                string projectsCsv = Convert.ToString(dr["ProjectId"]) ?? "";
                                var ids = projectsCsv
                                    .Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                                    //.Select(s => int.Parse(s.Trim()));
                                    .Select(s => { int id; return int.TryParse(s.Trim(), out id) ? (int?)id : null; }).Where(id => id.HasValue).Select(id => id.Value); 
                                allowedProjectIds.AddRange(ids);
                            }
                        }
                    }
                }
            }

            return allowedProjectIds.Distinct().ToList();
        }
    }

    public class ProjectMenuViewModel
    {
        public List<Project> Projects { get; set; } = new List<Project>();
        public List<int> SelectedProjectIds { get; set; } = new List<int>();

        public bool IsAllSelected => SelectedProjectIds == null || SelectedProjectIds.Count == 0 || SelectedProjectIds.Count == Projects.Count;
    }
}