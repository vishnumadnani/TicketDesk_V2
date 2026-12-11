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
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Dapper;
using Microsoft.AspNet.Identity;
using TicketDesk.Web.Identity.Model;

namespace TicketDesk.Web.Identity
{
    public class TicketDeskUserManager : UserManager<TicketDeskUser>
    {
        private TdIdentityContext _context;
        private readonly UserManager<TicketDeskUser> _userManager;
        private readonly RoleManager<TicketDeskRole> _roleManager;
        string connectionString = ConfigurationManager.ConnectionStrings["TicketDesk"].ConnectionString;

        public TicketDeskUserManager(IUserStore<TicketDeskUser> store,
            TdIdentityContext context, UserManager<TicketDeskUser> userManager, RoleManager<TicketDeskRole> roleManager)
            : base(store)
        {
            ConfigureUserManager();
            _context = context;
            _userManager = userManager;
            _roleManager = roleManager;
        }

        public UserDisplayInfoCache InfoCache { get { return new UserDisplayInfoCache(this); } }

        public bool IsTdHelpDeskUser(string userId)
        {
            // avoid calling async role checks synchronously to prevent DbContext concurrent async ops
            var helpDeskRole = _context.Roles.FirstOrDefault(r => r.Name == "TdHelpDeskUsers");
            if (helpDeskRole != null)
            {
                var isInRole = _context.Users.Any(u => u.Id == userId && u.Roles.Any(rr => rr.RoleId == helpDeskRole.Id));
                if (isInRole) return true;
            }
            return IsTdAdministrator(userId);
        }

        public bool IsTdInternalUser(string userId)
        {
            var internalRole = _context.Roles.FirstOrDefault(r => r.Name == "TdInternalUsers");
            if (internalRole != null)
            {
                var isInRole = _context.Users.Any(u => u.Id == userId && u.Roles.Any(rr => rr.RoleId == internalRole.Id));
                if (isInRole) return true;
            }
            return IsTdHelpDeskUser(userId);
        }

        public bool IsTdAdministrator(string userId)
        {
            var adminRole = _context.Roles.FirstOrDefault(r => r.Name == "TdAdministrators");
            if (adminRole == null) return false;
            return _context.Users.Any(u => u.Id == userId && u.Roles.Any(rr => rr.RoleId == adminRole.Id));
        }

        public bool IsTdPendingUser(string userId)
        {
            var pendingRole = _context.Roles.FirstOrDefault(r => r.Name == "TdPendingUsers");
            if (pendingRole == null) return false;
            return _context.Users.Any(u => u.Id == userId && u.Roles.Any(rr => rr.RoleId == pendingRole.Id));
        }

        public bool IsTdManagerUser(string userId)
        {
            return this.IsInRole(userId, "VGManager") | this.IsInRole(userId, "KiraManager") | this.IsInRole(userId, "TDManager");
        }

        private void ConfigureUserManager()
        {
            UserValidator = new UserValidator<TicketDeskUser>(this)
            {
                AllowOnlyAlphanumericUserNames = false,
                RequireUniqueEmail = true
            };

            // Configure validation logic for passwords
            PasswordValidator = new PasswordValidator
            {
                RequiredLength = 5,
                RequireNonLetterOrDigit = false,
                RequireDigit = false,
                RequireLowercase = false,
                RequireUppercase = false,
            };

            // Configure user lockout defaults
            UserLockoutEnabledByDefault = true;
            DefaultAccountLockoutTimeSpan = TimeSpan.FromMinutes(5);
            MaxFailedAccessAttemptsBeforeLockout = 5;
        }

        public async Task<(bool Succeeded, string[] Errors)> UpdateUserAsync(TicketDeskUser user, IEnumerable<string> roles)
        {

            var result = await _userManager.UpdateAsync(user);
            if (!result.Succeeded)
                return (false, result.Errors.ToArray());


            if (roles != null)
            {
                var userRoles = await _userManager.GetRolesAsync(user.Id);

                var rolesToRemove = userRoles.Except(roles).ToArray();
                var rolesToAdd = roles.Except(userRoles).Distinct().ToArray();

                if (rolesToRemove.Any())
                {
                    result = await _userManager.RemoveFromRolesAsync(user.Id, rolesToRemove);
                    if (!result.Succeeded)
                        return (false, result.Errors.ToArray());

                }



                if (rolesToAdd.Any())
                {
                    //result = await _userManager.AddToRolesAsync(user, rolesToAdd);
                    //if (!result.Succeeded)
                    //    return (false, result.Errors.Select(e => e.Description).ToArray());



                    foreach (var item in rolesToAdd)
                    {
                        var role = await _roleManager.FindByIdAsync(item);
                        var userResult = await _userManager.AddToRoleAsync(user.Id, role.Name);
                        if (!userResult.Succeeded)
                            return (false, userResult.Errors.ToArray());
                    }

                }
            }

            return (true, new string[] { });
        }



        public async Task<Tuple<bool, string[]>> DeleteUserAsync(string userId)
        {
            var user = await _userManager.FindByIdAsync(userId);

            if (user != null)
                return await DeleteUserAsync(user);

            return Tuple.Create(true, new string[] { });
        }

        public async Task<Tuple<bool, string[]>> DeleteUserAsync(TicketDeskUser user)
        {
            var result = await _userManager.DeleteAsync(user);
            return Tuple.Create(result.Succeeded, result.Errors.ToArray());
        }

        public IEnumerable<MenuItemViewModel> GetMenuItems(string userid, string ctr, string action)
        {
            using (var connection = new SqlConnection(connectionString))
            {
                var parameters = new DynamicParameters();
                parameters.Add("@controller", ctr);
                parameters.Add("@action", action);
                parameters.Add("@userid", userid);
                return connection.Query<MenuItemViewModel>("uspGetUserPermission", parameters, commandType: CommandType.StoredProcedure);
            }
        }

    }
}