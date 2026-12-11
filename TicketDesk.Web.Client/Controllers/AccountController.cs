using System;
using System.Configuration;
using System.Linq;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;
using Microsoft.AspNet.Identity;
using Microsoft.Owin.Security;
using TicketDesk.PushNotifications;
using TicketDesk.PushNotifications.Model;
using TicketDesk.Web.Client.Models;
using TicketDesk.Web.Identity;
using TicketDesk.Web.Identity.Model;
using TicketDesk.Localization.Controllers;

namespace TicketDesk.Web.Client.Controllers
{
    [TdAuthorizeAttribute]
    [RoutePrefix("account")]
    [Route("{action=manage}")]
    public class AccountController : Controller
    {
        private TicketDeskUserManager UserManager { get; set; }
        private TicketDeskSignInManager SignInManager { get; set; }
        private TdPushNotificationContext NotificationContext { get; set; }
        public AccountController(TicketDeskUserManager userManager, TicketDeskSignInManager signInManager, TdPushNotificationContext notificationContext)
        {
            UserManager = userManager;
            SignInManager = signInManager;
            NotificationContext = notificationContext;
        }


        [Route("manage")]
        public ActionResult Manage(AccountMessageId? message)
        {
            ViewBag.StatusMessage =
               message == AccountMessageId.ChangePasswordSuccess ? Strings.ChangePasswordSuccess
               : message == AccountMessageId.Error ? Strings.Error
               : message == AccountMessageId.ProfileSaveSuccess ? Strings.ProfileSaveSuccess
               : "";
            return View();
        }

        [Route("change-password")]
        public ActionResult ChangePassword(AccountMessageId? message = null)
        {
            ViewBag.StatusMessage = message == AccountMessageId.ChangePasswordSuccess ? Strings.ChangePasswordSuccess : "";
            return View();
        }

        [Route("change-password")]
        [HttpPost]
        public async Task<ActionResult> ChangePassword(AccountPasswordViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }
            var demoMode = (ConfigurationManager.AppSettings["ticketdesk:DemoModeEnabled"] ?? "false").Equals("true", StringComparison.InvariantCultureIgnoreCase);
            if (demoMode)
            {
                ModelState.AddModelError("Password", Strings.UnableToChangeDemoUser);
            }
            else { 
            var result =
                    await
                        UserManager.ChangePasswordAsync(User.Identity.GetUserId(), model.OldPassword, model.NewPassword);
                if (result.Succeeded)
                {
                    var user = await UserManager.FindByIdAsync(User.Identity.GetUserId());
                    if (user != null)
                    {
                        await SignInAsync(user, isPersistent: false);
                    }
                    return RedirectToAction("ChangePassword", new { message = AccountMessageId.ChangePasswordSuccess });
                }
                AddErrors(result);
            }
            
            return View(model);
        }

        [Route("edit-profile")]
        public async Task<ActionResult> EditProfile(AccountMessageId? message = null)
        {
            var user = await UserManager.FindByIdAsync(User.Identity.GetUserId());

            var model = new AccountProfileViewModel
            {
                UserName = !string.IsNullOrEmpty(user.UserName) ? user.UserName : user.DisplayName,
                DisplayName = !string.IsNullOrEmpty(user.DisplayName) ? user.DisplayName : user.UserName,
                Email = user.Email,
                PhoneNumber = user.PhoneNumber
            };
            ViewBag.StatusMessage = message == AccountMessageId.ProfileSaveSuccess ? Strings.ProfileSaveSuccess : "";
            return View(model);
        }

        [Route("edit-profile")]
        [HttpPost]
        public async Task<ActionResult> EditProfile(AccountProfileViewModel model)
        {
            var user = await UserManager.FindByIdAsync(User.Identity.GetUserId());

            var nameToUse = !string.IsNullOrWhiteSpace(model.UserName)
                ? model.UserName
                : (!string.IsNullOrWhiteSpace(model.DisplayName) ? model.DisplayName : user.UserName);

            model.UserName = nameToUse;
            model.DisplayName = nameToUse;

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var oldEmail = user.Email;

            var demoMode = (ConfigurationManager.AppSettings["ticketdesk:DemoModeEnabled"] ?? "false").Equals("true", StringComparison.InvariantCultureIgnoreCase);
            if (demoMode && oldEmail.EndsWith("@example.com", StringComparison.InvariantCultureIgnoreCase))
            {
                ModelState.AddModelError("Email", Strings.UnableToChangeDemoUser);
            }
            else
            {
                user.Email = model.Email;
                user.UserName = nameToUse;
                user.DisplayName = nameToUse;
                user.PhoneNumber = model.PhoneNumber;
                var result = await UserManager.UpdateAsync(user);

                if (result.Succeeded)
                {
                    UserManager.InfoCache.ClearCache();
                    await ResetMailEmailDestination(user, oldEmail);

                    AuthenticationManager.SignOut();
                    await SignInManager.SignInAsync(user, false, false);
                    return RedirectToAction("EditProfile", new { message = AccountMessageId.ProfileSaveSuccess });
                }
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError("", error);
                }
            }
            return View(model);
        }

        private async Task ResetMailEmailDestination(TicketDeskUser user, string oldEmail)
        {
            var noteSettings =
                await NotificationContext.SubscriberPushNotificationSettingsManager.GetSettingsForSubscriberAsync(user.Id);
            if (noteSettings == null)
            {
                noteSettings = new SubscriberNotificationSetting { SubscriberId = user.Id, IsEnabled = true };
                NotificationContext.SubscriberPushNotificationSettingsManager.AddSettingsForSubscriber(noteSettings);
            }
            if (noteSettings.PushNotificationDestinations == null)
            {
                noteSettings.PushNotificationDestinations = new System.Collections.Generic.List<PushNotificationDestination>();
            }
            var dest = noteSettings.PushNotificationDestinations.FirstOrDefault(
                d => d.DestinationType == "email" && (oldEmail == null || d.DestinationAddress == oldEmail));
            if (dest == null)
            {
                dest = new PushNotificationDestination() { SubscriberId = user.Id, DestinationType = "email" };
                noteSettings.PushNotificationDestinations.Add(dest);
            }
            dest.DestinationAddress = user.Email;
            dest.SubscriberName = user.DisplayName;
            await NotificationContext.SaveChangesAsync();
        }

        public enum AccountMessageId
        {
            ChangePasswordSuccess,
            ProfileSaveSuccess,
            Error
        }
        private IAuthenticationManager AuthenticationManager
        {
            get
            {
                return HttpContext.GetOwinContext().Authentication;
            }
        }

        private async Task SignInAsync(TicketDeskUser user, bool isPersistent)
        {
            AuthenticationManager.SignOut(DefaultAuthenticationTypes.ExternalCookie, DefaultAuthenticationTypes.TwoFactorCookie);
            AuthenticationManager.SignIn(new AuthenticationProperties { IsPersistent = isPersistent }, await user.GenerateUserIdentityAsync(UserManager));
        }

        private void AddErrors(IdentityResult result)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError("", error);
            }
        }
    }
}