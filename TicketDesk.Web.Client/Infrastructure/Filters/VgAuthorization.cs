using log4net;
using Microsoft.AspNet.Identity;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Caching;
using System.Web.Mvc;
using TicketDesk.Domain;
using TicketDesk.Web.Identity;
using TicketDesk.Web.Identity.Model;

namespace TicketDesk.Web.Client.Infrastructure.Filters
{
    public class VgAuthorization : AuthorizeAttribute
    {
        private static readonly MemoryCache Cache = MemoryCache.Default;
        private static readonly ILog log = LogManager.GetLogger("ErrorAppender");

        public VgAuthorization()
        { }

        public override void OnAuthorization(AuthorizationContext filterContext)
        {
            base.OnAuthorization(filterContext);
            if (filterContext == null || filterContext.HttpContext == null)
            {
                return;
            }

            // If user is not logged in, base.OnAuthorization will redirect them to Login
            if (!filterContext.HttpContext.User.Identity.IsAuthenticated)
            {
                return;
            }

            if (filterContext.ActionDescriptor != null)
            {
                var action = filterContext.ActionDescriptor.ActionName;
                var controller = filterContext.ActionDescriptor.ControllerDescriptor.ControllerName;

                // Bypass check for specific AJAX endpoints, landing page, common user screens or when user is Administrator
                //TODO: Added By Vishnu 26-10-2026 - Allow all authenticated users to access Home and main Ticket Center dashboard
                if ((controller.Equals("Home", StringComparison.OrdinalIgnoreCase)) ||
                    (controller.Equals("TicketCenter", StringComparison.OrdinalIgnoreCase) &&
                     action.Equals("Index", StringComparison.OrdinalIgnoreCase)) ||
                    (controller.Equals("TicketActivity", StringComparison.OrdinalIgnoreCase) &&
                    (action.Equals("GetDisabledHolidays", StringComparison.OrdinalIgnoreCase) ||
                     action.Equals("GetApprovedTask", StringComparison.OrdinalIgnoreCase) ||
                     action.Equals("ChangeKanbanStatus", StringComparison.OrdinalIgnoreCase) ||
                     action.Equals("SupplyMoreInfo", StringComparison.OrdinalIgnoreCase))) ||
                    (controller.Equals("Search", StringComparison.OrdinalIgnoreCase) &&
                     action.Equals("QuickSearch", StringComparison.OrdinalIgnoreCase)) ||
                    (controller.Equals("ProjectSettings", StringComparison.OrdinalIgnoreCase) &&
                     action.Equals("UpdateColor", StringComparison.OrdinalIgnoreCase)) ||
                    (controller.Equals("Role", StringComparison.OrdinalIgnoreCase) &&
                     action.Equals("Delete", StringComparison.OrdinalIgnoreCase)) ||
                    controller.Equals("Reports", StringComparison.OrdinalIgnoreCase) ||
                    controller.Equals("File", StringComparison.OrdinalIgnoreCase))
                {
                    return; // Skip custom permission check for authenticated users
                }
            }

            // Allow Administrators full access
            if (filterContext.HttpContext.User.IsInRole("TdAdministrators") ||
                filterContext.HttpContext.User.IsInRole("Administrator") ||
                filterContext.HttpContext.User.IsInRole("Admin"))
            {
                return;
            }

            if (!IsUserAuthorizedAsync(filterContext))
            {
                if (filterContext.HttpContext.Request.IsAjaxRequest())
                {
                    filterContext.Result = new JsonResult
                    {
                        Data = new { success = false, message = "Access Denied: You do not have permission to perform this action." },
                        JsonRequestBehavior = JsonRequestBehavior.AllowGet
                    };
                }
                else if (filterContext.IsChildAction)
                    filterContext.Result = new HttpStatusCodeResult(403);
                else
                    filterContext.Result = new RedirectToRouteResult("AccessDenied", null, false);
            }
        }

        private bool IsUserAuthorizedAsync(AuthorizationContext filterContext)
        {
            //var usermanager = this.GetUserManager(filterContext.HttpContext);
            var controller = filterContext.ActionDescriptor.ControllerDescriptor.ControllerName;
            var action = filterContext.ActionDescriptor.ActionName;

            var isPermitted = HasPermission(filterContext, filterContext.HttpContext.User.Identity.GetUserId(), controller.ToString(), action.ToString());
            log.Info("isPermitted : " + isPermitted + "~IsChild Action:" + filterContext.IsChildAction + "  controller: [" + controller + "] action:[" + action + "] ");
            return isPermitted;
            //return isPermitted;
        }

        private TicketDeskUserManager GetUserManager()
        {
            return DependencyResolver.Current.GetService<TicketDeskUserManager>();
        }

        //public bool HasPermission(AuthorizationContext filterContext, string userId, string controller, string action)
        //{
        //    var key = $"Permission_{userId}_{controller}_{action}";
        //    var usermanager = this.GetUserManager(filterContext.HttpContext);
        //    if (Cache.Contains(key))
        //        return (bool)Cache[key];
        //    var permitted = usermanager.GetMenuItems(userId, controller, action);
        //    Cache.Add(key, permitted, DateTimeOffset.Now.AddMinutes(20));
        //    return permitted;
        //}

        public bool HasPermission(AuthorizationContext filterContext, string userId, string controller, string action)
        {
            var key = $"UserMenu_{userId}";
            var userManager = GetUserManager();
            List<MenuItemViewModel> menuItems;

            if (Cache.Contains(key))
            {
                menuItems = (List<MenuItemViewModel>)Cache[key];
            }
            else
            {
                // Fetch the user's FULL menu/permission set once — not scoped to this one controller/action
                menuItems = userManager.GetMenuItems(userId, null, null).ToList();
                Cache.Add(key, menuItems, DateTimeOffset.Now.AddMinutes(1));
            }

            var SubTicketRights = menuItems.FirstOrDefault(n => n.ActionName.Equals("subticket", StringComparison.OrdinalIgnoreCase));
            var approvedItem = menuItems.FirstOrDefault(n => n.ActionName.Equals("getapprovedtask", StringComparison.OrdinalIgnoreCase));
            var editRights = menuItems.FirstOrDefault(n => n.ControllerName.Equals("TicketActivity", StringComparison.OrdinalIgnoreCase) && n.ActionName.Equals("editticketinfo", StringComparison.OrdinalIgnoreCase));
            var HoldRights = menuItems.FirstOrDefault(n => n.ActionName.Equals("hold", StringComparison.OrdinalIgnoreCase));
            TicketApprovalContext.HasApprovePermission = approvedItem != null && (approvedItem.Visible == true);
            TicketApprovalContext.HasSubTicket = SubTicketRights != null && (SubTicketRights.Visible == true);
            TicketApprovalContext.HasEditPermission = editRights != null && (editRights.Visible == true);
            TicketApprovalContext.HasHoldPermission = HoldRights != null && (HoldRights.Visible == true);

            // Hold and UnHold share the combined same permission
            if (controller.Equals("TicketActivity", StringComparison.OrdinalIgnoreCase) &&
                (action.Equals("unhold", StringComparison.OrdinalIgnoreCase) || action.Equals("hold", StringComparison.OrdinalIgnoreCase)))
            {
                return HoldRights != null && (HoldRights.Visible == true);
            }

            return menuItems.Any(x => x.ControllerName.Equals(controller, StringComparison.OrdinalIgnoreCase) &&
                x.ActionName.Equals(action, StringComparison.OrdinalIgnoreCase));
        }
    }
}