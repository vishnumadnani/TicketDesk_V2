using Microsoft.AspNet.Identity;
using Microsoft.AspNet.SignalR;
using PagedList;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.Entity;
using System.Linq;
using System.Threading.Tasks;
using System.Web.Hosting;
using System.Web.Mvc;
using TicketDesk.Domain;
using TicketDesk.Domain.Model;
using TicketDesk.Localization.Controllers;
using TicketDesk.PushNotifications;
using TicketDesk.PushNotifications.Model;
using TicketDesk.Web.Client.Infrastructure.Filters;
using TicketDesk.Web.Client.Infrastructure.PushNotifications;
using TicketDesk.Web.Client.Models;
using TicketDesk.Web.Identity;
using TicketDesk.Web.Identity.Model;

namespace TicketDesk.Web.Client.Controllers
{
    [RoutePrefix("admin")]
    
    public class UserAdministrationController : Controller
    {
        private TicketDeskUserManager UserManager { get; set; }
        private TicketDeskRoleManager RoleManager { get; set; }
        private TdDomainContext DomainContext { get; set; }

        public UserAdministrationController(
            TicketDeskUserManager userManager,
            TicketDeskRoleManager roleManager,
            TdDomainContext domainContext)
        {
            UserManager = userManager;
            RoleManager = roleManager;
            DomainContext = domainContext;
        }

        [VgAuthorization]
        [Route("users/{page:int?}")]
        public async Task<ActionResult> Index(int? page, int? pageSize = 14, string search = null)
        {
            var allUsers = await UserManager.Users.OrderBy(u => u.DisplayName).ToListAsync();
            ViewBag.AllRolesList = await RoleManager.Roles.ToListAsync();
            ViewBag.AllUsersList = allUsers;
            ViewBag.UsersList = new SelectList(allUsers, "Id", "DisplayName");
            ViewBag.SearchQuery = search;
            var users = await GetUsersForListAsync(page ?? 1, pageSize ?? 14, search);
            return View(users);
        }

        [Route("users/page/{page:int?}")]
        public async Task<ActionResult> PageList(int? page = 1, int? pageSize = 14, string search = null)
        {
            var allUsers = await UserManager.Users.OrderBy(u => u.DisplayName).ToListAsync();
            ViewBag.AllRolesList = await RoleManager.Roles.ToListAsync();
            ViewBag.AllUsersList = allUsers;
            ViewBag.UsersList = new SelectList(allUsers, "Id", "DisplayName");
            ViewBag.SearchQuery = search;
            var users = await GetUsersForListAsync(page ?? 1, pageSize ?? 14, search);
            return PartialView("_UserList", users);
        }

        [VgAuthorization]
        [Route("user/delete/{id?}")]
        [HttpPost]
        public async Task<ActionResult> Delete(string id)
        {
            //does user to delete exist?
            var user = await UserManager.FindByIdAsync(id);
            if (user == null)
            {
                if (Request.IsAjaxRequest())
                {
                    return Json(new { success = false, message = "User not found." });
                }
                return RedirectToAction("Index");
            }

            //checks for current user
            var currentUser = await UserManager.FindByIdAsync(this.User.Identity.GetUserId());
            if (user == currentUser)
            {
                if (Request.IsAjaxRequest())
                {
                    return Json(new { success = false, message = Strings.CannotRemoveCurrentUser });
                }
                ModelState.AddModelError("", Strings.CannotRemoveCurrentUser);
            }
            else
            {
                try
                {
                    await UserManager.DeleteAsync(user);
                    if (Request.IsAjaxRequest())
                    {
                        return Json(new { success = true, message = "User deleted successfully." });
                    }
                    return RedirectToAction("Index");
                }
                catch (Exception ex)
                {
                    if (Request.IsAjaxRequest())
                    {
                        return Json(new { success = false, message = ex.Message });
                    }
                }
                ModelState.AddModelError("", Strings.UnableToRemoveUser);
            }

            return RedirectToAction("Edit", new { id });
        }

        [VgAuthorization]
        [Route("user/details/{id?}")]
        [HttpGet]
        public async Task<ActionResult> GetUserDetails(string id)
        {
            var user = await UserManager.FindByIdAsync(id);
            if (user == null)
            {
                return Json(new { success = false, message = "User not found." }, JsonRequestBehavior.AllowGet);
            }
            var isLocked = (user.LockoutEndDateUtc ?? DateTime.MinValue) > DateTime.UtcNow &&
                           (user.LockoutEndDateUtc ?? DateTime.MinValue) < DateTime.MaxValue;
            var isDisabled = (user.LockoutEndDateUtc ?? DateTime.MinValue) == DateTime.MaxValue;
            var userRoleIds = user.Roles.Select(r => r.RoleId).ToList();

            return Json(new
            {
                success = true,
                id = user.Id,
                userName = user.UserName,
                email = user.Email,
                displayName = user.DisplayName,
                designationName = user.DesignationName ?? "",
                headUserId = user.HeadUserId ?? "",
                hodUserId = user.HodUserId ?? "",
                isLocked = isLocked,
                isDisabled = isDisabled,
                roles = userRoleIds
            }, JsonRequestBehavior.AllowGet);
        }

        [VgAuthorization]
        [Route("user/update")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> UpdateUser(UserEditViewModel model)
        {
            if (string.IsNullOrWhiteSpace(model.Id))
            {
                return Json(new { success = false, message = "User ID is required." });
            }

            var user = await UserManager.FindByIdAsync(model.Id);
            if (user == null)
            {
                return Json(new { success = false, message = "User not found." });
            }

            var previousHeadUserId = user.HeadUserId;
            var newHeadUserId = string.IsNullOrWhiteSpace(model.HeadUserId) ? null : model.HeadUserId;
            var newHodUserId = string.IsNullOrWhiteSpace(model.HodUserId) ? null : model.HodUserId;



            // Update user properties
            if (!string.IsNullOrWhiteSpace(model.UserName)) user.UserName = model.UserName;
            if (!string.IsNullOrWhiteSpace(model.Email)) user.Email = model.Email;
            user.DisplayName = !string.IsNullOrWhiteSpace(model.DisplayName) ? model.DisplayName : user.UserName;
            user.DesignationName = string.IsNullOrWhiteSpace(model.DesignationName) ? null : model.DesignationName.Trim();
            user.HeadUserId = newHeadUserId;
            user.HodUserId = newHodUserId;

            var updateResult = await UserManager.UpdateAsync(user);
            if (!updateResult.Succeeded)
            {
                return Json(new { success = false, message = string.Join("<br/>", updateResult.Errors) });
            }

            // If a Head user has been assigned or changed, immediately notify the assigned Head user
            if (!string.IsNullOrEmpty(user.HeadUserId) && user.HeadUserId != previousHeadUserId)
            {
                await SendHeadAssignmentNotification(user.HeadUserId, user.DisplayName, user.UserName);
            }

            // Update Password if provided
            if (!string.IsNullOrWhiteSpace(model.Password))
            {
                if (model.Password != model.ConfirmPassword)
                {
                    return Json(new { success = false, message = "Password and Confirmation Password do not match." });
                }
                var token = await UserManager.GeneratePasswordResetTokenAsync(user.Id);
                var passResult = await UserManager.ResetPasswordAsync(user.Id, token, model.Password);
                if (!passResult.Succeeded)
                {
                    return Json(new { success = false, message = string.Join("<br/>", passResult.Errors) });
                }
            }

            // Set Lockout / Disabled
            DateTimeOffset newLockoutDate = DateTimeOffset.MinValue;
            if (model.IsDisabled)
            {
                newLockoutDate = DateTimeOffset.MaxValue;
            }
            else if (model.IsLocked)
            {
                newLockoutDate = DateTimeOffset.Now.Add(UserManager.DefaultAccountLockoutTimeSpan);
            }
            await UserManager.SetLockoutEndDateAsync(user.Id, newLockoutDate);

            // Update Roles
            var newRoles = model.Roles ?? new List<string>();
            var currentRoleIds = user.Roles.Select(ur => ur.RoleId).ToList();
            var roleIdsToRemove = currentRoleIds.Except(newRoles).ToList();
            if (User.Identity.GetUserId() == user.Id)
            {
                var adminRole = await RoleManager.Roles.FirstOrDefaultAsync(r => r.Name == "tdAdministrators");
                if (adminRole != null) roleIdsToRemove.Remove(adminRole.Id);
            }
            var roleIdsToAdd = newRoles.Except(currentRoleIds).ToList();

            await RemoveRoles(roleIdsToRemove, user);
            await AddRoles(roleIdsToAdd, user);

            UserManager.InfoCache.ClearCache();

            return Json(new { success = true, message = "User updated successfully." });
        }
        
        [VgAuthorization]
        [Route("user/{id?}")]
        public async Task<ActionResult> Edit(string id)
        {
            //ViewBag.AllRolesList = await RoleManager.Roles.ToListAsync();
            var user = await UserManager.FindByIdAsync(id);
            if (user == null)
            {
                return RedirectToAction("Index");
            }
            var model = new UserAccountInfoViewModel(user, user.Roles.Select(r => r.RoleId));
            var tdPendingRole = RoleManager.Roles.FirstOrDefault(r => r.Name == "TdPendingUsers");

            ViewBag.TdPendingUsersRoleId = tdPendingRole == null ? "" : tdPendingRole.Id;

            var users = await UserManager.Users.Where(u => u.Id != id).OrderBy(u => u.DisplayName).ToListAsync();
            ViewBag.UsersList = new SelectList(users, "Id", "DisplayName");

            return View(model);
        }

        [VgAuthorization]
        [Route("user/{id?}")]
        [HttpPost]
        public async Task<ActionResult> Edit(UserAccountInfoViewModel model)
        {
            var tdPendingRole = RoleManager.Roles.FirstOrDefault(r => r.Name == "TdPendingUsers");
            ViewBag.TdPendingUsersRoleId = tdPendingRole == null ? "" : tdPendingRole.Id;
            if (!ModelState.IsValid)
            {
                var users = await UserManager.Users.Where(u => u.Id != model.User.Id).OrderBy(u => u.DisplayName).ToListAsync();
                ViewBag.UsersList = new SelectList(users, "Id", "DisplayName");
                return View(model);
            }

            var user = await UserManager.FindByIdAsync(model.User.Id);
            var demoMode = (ConfigurationManager.AppSettings["ticketdesk:DemoModeEnabled"] ?? "false").Equals("true", StringComparison.InvariantCultureIgnoreCase);
            if (demoMode && model.User.Email.EndsWith("@example.com", StringComparison.InvariantCultureIgnoreCase))
            {
                ModelState.AddModelError("Profile", Strings.UnableToChangeDemoUser);
            }
            else
            {
                //deal with locks first
                if (await SetLockout(model, user))
                {
                    //do user info updates
                    if (await UpdateUserInfo(user, model))
                    {
                        //if any roles other than pending are selected, make sure we remove the pending role from the model first
                        if (tdPendingRole != null)
                        {
                            if (model.Roles.Any(r => r != tdPendingRole.Id))
                            {
                                var mRoles = model.Roles.ToList();
                                mRoles.Remove(tdPendingRole.Id);
                                model.Roles = mRoles;
                            }
                        }

                        //get role changes
                        var roleIdsToRemove = user.Roles.Select(ur => ur.RoleId).Except(model.Roles).ToList();

                        if (User.Identity.GetUserId() == user.Id)
                        {
                            //stop current user from removing their own admin role
                            roleIdsToRemove = roleIdsToRemove.Except(RoleManager.Roles.Where(r => r.Name == "tdAdministrators").Select(r => r.Id)).ToList();
                        }

                        var roleIdsToAdd = model.Roles.Except(user.Roles.Select(ur => ur.RoleId)).ToList();
                        //do role removes
                        if (await RemoveRoles(roleIdsToRemove, user))
                        {
                            //do role adds
                            if (await AddRoles(roleIdsToAdd, user))
                            {
                                //everything worked, return to index (if anything failed, will return to the edit user view)
                                return RedirectToAction("Index");
                            }
                        }
                    }
                }
            }
            //Since the above operations could be partially committed before a failure,
            //  we will re-get the user so we are sure the screen will accurately show
            //  the current data. Model errors will have been added by the respective
            //  update operations that failed
            user = await UserManager.FindByIdAsync(model.User.Id);
            model = new UserAccountInfoViewModel(user, user.Roles.Select(r => r.RoleId));

            var usersList = await UserManager.Users.Where(u => u.Id != model.User.Id).OrderBy(u => u.DisplayName).ToListAsync();
            ViewBag.UsersList = new SelectList(usersList, "Id", "DisplayName");

            return View(model);
        }
        [VgAuthorization]
        [Route("new")]
        public async Task<ActionResult> New()
        {
            var users = await UserManager.Users.OrderBy(u => u.DisplayName).ToListAsync();
            ViewBag.UsersList = new SelectList(users, "Id", "DisplayName");
            return View();
        }

        [Route("new")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> New(UserRegisterViewModel model)
        {
            if (string.IsNullOrWhiteSpace(model.DisplayName) && (!string.IsNullOrWhiteSpace(model.FirstName) || !string.IsNullOrWhiteSpace(model.LastName)))
            {
                model.DisplayName = $"{model.FirstName} {model.LastName}".Trim();
            }

            if (ModelState.IsValid)
            {
                var displayName = !string.IsNullOrWhiteSpace(model.DisplayName) ? model.DisplayName : model.UserName;
                var user = new TicketDeskUser
                {
                    UserName = model.UserName,
                    Email = model.Email,
                    DisplayName = displayName,
                    DesignationName = string.IsNullOrWhiteSpace(model.DesignationName) ? null : model.DesignationName.Trim(),
                    HeadUserId = model.HeadUserId,
                    HodUserId = model.HodUserId
                };
                var result = await UserManager.CreateAsync(user, model.Password);
                if (result.Succeeded)
                {
                    // Explicitly update DesignationName in DB to guarantee persistence
                    if (!string.IsNullOrWhiteSpace(model.DesignationName))
                    {
                        var createdUser = await UserManager.FindByIdAsync(user.Id);
                        if (createdUser != null)
                        {
                            createdUser.DesignationName = model.DesignationName.Trim();
                            await UserManager.UpdateAsync(createdUser);
                        }
                    }

                    if (DomainContext?.TicketDeskSettings?.SecuritySettings?.DefaultNewUserRoles != null)
                    {
                        var defaultRoles = DomainContext.TicketDeskSettings.SecuritySettings.DefaultNewUserRoles.ToArray();
                        if (defaultRoles != null && defaultRoles.Length > 0)
                        {
                            await UserManager.AddToRolesAsync(user.Id, defaultRoles);
                        }
                    }
                    HostingEnvironment.QueueBackgroundWorkItem(ct =>
                    {
                        using (var notificationContext = new TdPushNotificationContext())
                        {
                            notificationContext.SubscriberPushNotificationSettingsManager.AddSettingsForSubscriber(
                                new SubscriberNotificationSetting
                                {
                                    SubscriberId = user.Id,
                                    IsEnabled = true,
                                    PushNotificationDestinations = new[]
                                    {
                                        new PushNotificationDestination()
                                        {
                                            DestinationType = "email",
                                            DestinationAddress = user.Email,
                                            SubscriberName = user.DisplayName
                                        }
                                    }
                                });
                            notificationContext.SaveChanges();
                        }
                    });

                    if (!string.IsNullOrEmpty(user.HeadUserId))
                    {
                        await SendHeadAssignmentNotification(user.HeadUserId, user.DisplayName, user.UserName);
                    }

                    UserManager.InfoCache.ClearCache();

                    if (Request.IsAjaxRequest())
                    {
                        return Json(new { success = true, message = "User created successfully." });
                    }
                    return RedirectToAction("Index");
                }
                AddErrors(result);
            }

            if (Request.IsAjaxRequest())
            {
                var errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).Where(e => !string.IsNullOrWhiteSpace(e)).ToList();
                return Json(new { success = false, message = string.Join("<br/>", errors), errors = errors });
            }

            // If we got this far, something failed, redisplay form
            var users = await UserManager.Users.OrderBy(u => u.DisplayName).ToListAsync();
            ViewBag.UsersList = new SelectList(users, "Id", "DisplayName");
            return View(model);
        }

        private async Task<IPagedList<UserAccountInfoViewModel>> GetUsersForListAsync(int page, int pageSize = 14, string search = null)
        {
            if (pageSize <= 0) pageSize = 14;
            var query = UserManager.Users.AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim().ToLower();
                query = query.Where(u =>
                    (u.DisplayName != null && u.DisplayName.ToLower().Contains(term)) ||
                    (u.Email != null && u.Email.ToLower().Contains(term)) ||
                    (u.UserName != null && u.UserName.ToLower().Contains(term)) ||
                    (u.DesignationName != null && u.DesignationName.ToLower().Contains(term)));
            }

            var users = await query
                .OrderBy(u => u.DisplayName)
                .Select(u => new UserAccountInfoViewModel
                {
                    User = u,
                    Roles = u.Roles.Select(r => r.RoleId),
                    IsLocked = (u.LockoutEndDateUtc ?? DateTime.MinValue) > DateTime.UtcNow &&
                               (u.LockoutEndDateUtc ?? DateTime.MinValue) < DateTime.MaxValue,
                    IsDisabled = (u.LockoutEndDateUtc ?? DateTime.MinValue) == DateTime.MaxValue
                })
                .ToPagedListAsync(page, pageSize);
            return users;
        }

        private async Task<bool> UpdateUserInfo(TicketDeskUser user, UserAccountInfoViewModel model)
        {
            var previousHeadUserId = user.HeadUserId;

            user.UserName = model.User.UserName;
            user.Email = model.User.Email;
            user.DisplayName = model.User.DisplayName;
            user.DesignationName = string.IsNullOrWhiteSpace(model.User.DesignationName) ? null : model.User.DesignationName.Trim();
            user.HeadUserId = model.User.HeadUserId;
            user.HodUserId = model.User.HodUserId;
            var result = await UserManager.UpdateAsync(user);
            if (!result.Succeeded)
            {
                AddErrors(result);
            }
            else
            {
                if (!string.IsNullOrEmpty(user.HeadUserId) && user.HeadUserId != previousHeadUserId)
                {
                    await SendHeadAssignmentNotification(user.HeadUserId, user.DisplayName, user.UserName);
                }
            }
            return result.Succeeded;
        }

        private async Task<bool> AddRoles(IEnumerable<string> roleIdsToAdd, TicketDeskUser user)
        {
            var roleNamesToAdd = RoleManager.Roles.Where(r => roleIdsToAdd.Any(ri => ri == r.Id)).Select(r => r.Name);
            if (roleNamesToAdd.Any())
            {
                var result = await UserManager.AddToRolesAsync(user.Id, await roleNamesToAdd.ToArrayAsync());
                if (!result.Succeeded)
                {
                    AddErrors(result);
                }
                return result.Succeeded;
            }
            return true;
        }

        private async Task<bool> RemoveRoles(IEnumerable<string> roleIdsToRemove, TicketDeskUser user)
        {
            var roleNamesToRemove = RoleManager.Roles.Where(r => roleIdsToRemove.Any(ri => ri == r.Id)).Select(r => r.Name);
            if (roleNamesToRemove.Any())
            {
                var result = await UserManager.RemoveFromRolesAsync(user.Id, await roleNamesToRemove.ToArrayAsync());
                if (!result.Succeeded)
                {
                    AddErrors(result);
                }
                return result.Succeeded;
            }
            return true;
        }

        private async Task<bool> SetLockout(UserAccountInfoViewModel model, TicketDeskUser user)
        {
            var currentlyLocked = UserManager.IsLockedOut(model.User.Id);
            var currentlyDisabled = currentlyLocked && (user.LockoutEndDateUtc ?? DateTime.MinValue).ToUniversalTime() == DateTime.MaxValue.ToUniversalTime();

            if (currentlyDisabled != model.IsDisabled || currentlyLocked != model.IsLocked)
            {
                DateTimeOffset newLockoutDate = DateTimeOffset.MinValue;
                if (model.IsDisabled)
                {
                    newLockoutDate = DateTimeOffset.MaxValue;
                }
                else if (model.IsLocked)
                {
                    newLockoutDate = DateTimeOffset.Now.Add(UserManager.DefaultAccountLockoutTimeSpan);
                }

                var result = await UserManager.SetLockoutEndDateAsync(model.User.Id, newLockoutDate);
                if (!result.Succeeded)
                {
                    AddErrors(result);
                }
                return result.Succeeded;
            }
            return true;
        }

        private void AddErrors(IdentityResult result)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError("", error);
            }
        }

        public async Task<ActionResult> ResetPassword(string userId = "")
        {
            if (string.IsNullOrEmpty(userId))
            {
                return Json(new { Success = false, Message = "Invalid User" });
            }

            string defaultPassword = ConfigurationManager.AppSettings["DefaultResetPassword"];
            TicketDeskUser user = await UserManager.FindByIdAsync(userId);
            string token = await UserManager.GeneratePasswordResetTokenAsync(userId);

            // Reset password using token
            var result = UserManager.ResetPassword(userId, token, defaultPassword);
            if (result.Succeeded)
            {
                return Json(new { Success = true, Message = "Password reset successfully." });
            }
            else
            {
                return Json(new { Success = false, Message = "Error" });
            }
        }

        private async Task SendHeadAssignmentNotification(string targetHeadUserId, string subordinateDisplayName, string subordinateUserName)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(targetHeadUserId))
                    return;

                var headUser = await UserManager.FindByIdAsync(targetHeadUserId);
                if (headUser == null)
                    return;

                string currentActor = User?.Identity?.Name ?? "Admin";
                var currentActorUser = await UserManager.FindByNameAsync(currentActor);
                string actorDisplayName = currentActorUser != null && !string.IsNullOrWhiteSpace(currentActorUser.DisplayName)
                    ? currentActorUser.DisplayName
                    : currentActor;

                string empDisplay = !string.IsNullOrWhiteSpace(subordinateDisplayName)
                    ? subordinateDisplayName
                    : (!string.IsNullOrWhiteSpace(subordinateUserName) ? subordinateUserName : "Employee");

                int refTicketId = 0;
                try
                {
                    refTicketId = DomainContext.Tickets.Select(t => t.TicketId).FirstOrDefault();
                }
                catch { }

                string title = "New Reporting Member Assigned";
                string description = $"{actorDisplayName} has assigned {empDisplay} under you as Reporting Head.";
                string formattedDesc = $"[TEAM] {title} - {description}";

                var noti = new Notification
                {
                    TicketID = refTicketId,
                    UserID = headUser.Id,
                    UserName = actorDisplayName,
                    NotiDescription = formattedDesc,
                    NotificationDate = DateTime.Now,
                    IsRead = 0
                };

                DomainContext.Notifications.Add(noti);
                await DomainContext.SaveChangesAsync();

                // SignalR real-time push to Head user session
                var hubContext = GlobalHost.ConnectionManager.GetHubContext<TicketNotificationHub>();
                if (hubContext != null)
                {
                    hubContext.Clients.User(headUser.Id).notifyNewEvent(
                        title,
                        actorDisplayName + ": " + description,
                        0
                    );

                    if (!string.IsNullOrEmpty(headUser.UserName) && headUser.UserName != headUser.Id)
                    {
                        hubContext.Clients.User(headUser.UserName).notifyNewEvent(
                            title,
                            actorDisplayName + ": " + description,
                            0
                        );
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("SendHeadAssignmentNotification error: " + ex);
            }
        }
    }
}