using Microsoft.AspNet.Identity;
using Microsoft.AspNet.Identity.EntityFramework;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Caching;
using System.Text;
using System.Threading.Tasks;
using TicketDesk.Web.Identity.Model;

namespace TicketDesk.Web.Identity
{
    
    public class TicketDeskAccountManager 
    {
        private static readonly MemoryCache Cache = MemoryCache.Default;
        private TdIdentityContext _context;
        private readonly UserManager<TicketDeskUser> _userManager;
        private readonly RoleManager<TicketDeskRole> _roleManager;
        private readonly TicketDeskUserManager ticketDeskUserManager;
        public TicketDeskAccountManager(TdIdentityContext context, UserManager<TicketDeskUser> userManager, RoleManager<TicketDeskRole> roleManager, TicketDeskUserManager ticketDeskUserManager)
        {
            _context = context;
            _userManager = userManager;
            _roleManager = roleManager;
            this.ticketDeskUserManager = ticketDeskUserManager;
        }
        public bool HasPermission(string userId, string controller, string action, bool ViewPermission)
        {
            if (string.IsNullOrEmpty(userId)) return false;

            var key = $"UserMenu_{userId}_{controller}_{action}_{ViewPermission}";
            
            List<MenuItemViewModel> menuItems;
            if (Cache.Contains(key))
            {
                menuItems = (List<MenuItemViewModel>)Cache[key];
            }
            else
            {
                menuItems = this.ticketDeskUserManager.GetMenuItems(userId, controller, action).ToList();
                Cache.Add(key, menuItems, DateTimeOffset.Now.AddMinutes(1));
            }
            var item = menuItems.FirstOrDefault(x => x.ControllerName.Equals(controller, StringComparison.OrdinalIgnoreCase) &&
                x.ActionName.Equals(action, StringComparison.OrdinalIgnoreCase));
            return item != null && item.Visible == ViewPermission;
        }
        /*
        public async Task<(bool Succeeded, string[] Errors)> CreateUserAsync(TicketDeskUser user, IEnumerable<string> roles, string password)
        {
            var result = await _userManager.CreateAsync(user, password);
            if (!result.Succeeded)
                return (false, result.Errors.ToArray());


            user = await _userManager.FindByNameAsync(user.UserName);

            try
            {
                result = await this._userManager.AddToRolesAsync(user.Id, roles.ToArray());
            }
            catch
            {
                await DeleteUserAsync(user);
                throw;
            }

            if (!result.Succeeded)
            {
                await DeleteUserAsync(user);
                return (false, result.Errors.ToArray());
            }

            return (true, new string[] { });
        }

        public async Task<(bool Succeeded, string[] Errors)> UpdateUserAsync(TicketDeskUser user)
        {
            return await UpdateUserAsync(user, null);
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
        */
    }


}
