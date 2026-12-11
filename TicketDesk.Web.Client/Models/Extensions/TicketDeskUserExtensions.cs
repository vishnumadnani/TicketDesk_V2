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
using System.Web.Mvc;
using TicketDesk.Web.Identity;
using TicketDesk.Web.Identity.Model;

namespace TicketDesk.Web.Client.Models
{
    public static class TicketDeskUserExtensions
    {
        public static SelectList ToUserSelectList(this IEnumerable<TicketDeskUser> users, bool includeEmpty,
            string selectedUserId)
        {
            return users.ToSelectList(u => u.Id, u => string.IsNullOrWhiteSpace(u.DesignationName) ? u.DisplayName : (u.DisplayName + " - " + u.DesignationName), selectedUserId, includeEmpty);
        }

        public static SelectList ToUserSelectList(this IEnumerable<TicketDeskUser> users, string selectedUserId, string emptyText)
        {
            return users.ToSelectList(u => u.Id, u => string.IsNullOrWhiteSpace(u.DesignationName) ? u.DisplayName : (u.DisplayName + " - " + u.DesignationName), emptyText, null, selectedUserId);
        }

        public static bool IsUserAdmin(this System.Security.Principal.IPrincipal user)
        {
            if (user == null || !user.Identity.IsAuthenticated) return false;
            return user.IsInRole("TdAdministrators") ||
                   user.IsInRole("Administrator") ||
                   user.IsInRole("Admin") ||
                   string.Equals(user.Identity.Name, "admin", System.StringComparison.OrdinalIgnoreCase);
        }

        public static bool CanSeeApproxDate(this System.Security.Principal.IPrincipal user)
        {
            if (user == null || !user.Identity.IsAuthenticated) return false;

            if (user.IsUserAdmin() || user.IsInRole("HOD") || user.IsInRole("Head"))
            {
                return true;
            }

            try
            {
                var userId = Microsoft.AspNet.Identity.IdentityExtensions.GetUserId(user.Identity);
                if (!string.IsNullOrEmpty(userId))
                {
                    var userManager = DependencyResolver.Current.GetService<TicketDeskUserManager>();
                    if (userManager != null)
                    {
                        var info = userManager.GetUserInfo(userId);
                        var desig = (info != null && !string.IsNullOrWhiteSpace(info.DesignationName)) ? info.DesignationName.Trim() : "";
                        if (string.Equals(desig, "admin", System.StringComparison.OrdinalIgnoreCase) ||
                            string.Equals(desig, "HOD", System.StringComparison.OrdinalIgnoreCase) ||
                            string.Equals(desig, "Head", System.StringComparison.OrdinalIgnoreCase))
                        {
                            return true;
                        }
                    }
                }
            }
            catch
            {
                // Fallback to role check on any error
            }

            return false;
        }
    }
}