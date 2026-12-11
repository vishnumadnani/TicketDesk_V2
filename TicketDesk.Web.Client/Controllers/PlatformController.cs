using System.Data.Entity;
using System.Linq;
using System.Threading.Tasks;
using System.Web.Mvc;
using TicketDesk.Domain;
using TicketDesk.Domain.Model;
using TicketDesk.Web.Client.Models;
using TicketDesk.Web.Identity;

namespace TicketDesk.Web.Client.Controllers
{
    [Authorize]
    [RoutePrefix("platform")]
    public class PlatformController : Controller
    {
        private TdDomainContext Context { get; set; }

        public PlatformController(TdDomainContext context)
        {
            Context = context;
        }

        // GET: /platform or /platform/index or /plateform
        [Route("")]
        [Route("index")]
        [Route("~/plateform")]
        public ActionResult Index()
        {
            ViewBag.Title = "Platform Dashboard & Design System";
            return View();
        }

        // GET: /platform/tickets/{listName?}/{page:int?}
        [Route("tickets/{listName?}/{page:int?}")]
        [Route("opentickets")]
        public async Task<ActionResult> Tickets(int? page, string listName)
        {
            var pageNumber = page ?? 1;
            var userId = Context.SecurityProvider.CurrentUserId;
            var userSettings = await Context.UserSettingsManager.GetSettingsForUserAsync(userId);
            var tdAccountManager = DependencyResolver.Current.GetService<TicketDeskAccountManager>();

            var userSettingsListSettings = userSettings.ListSettings
                     .Where(x => x.ListName == "livetickets"
                                 ? tdAccountManager.HasPermission(userId, "TicketActivity", "Live", true)
                                 : tdAccountManager.HasPermission(userId, "tickets", x.ListName, true))
                     .ToList();

            if (string.IsNullOrEmpty(listName))
            {
                listName = userSettingsListSettings.Count > 0 ? userSettingsListSettings[0].ListName.ToString() : "opentickets";
            }

            ViewBag.ListName = listName;
            ViewBag.FromList = listName;

            var viewModel = await TicketCenterListViewModel.GetViewModelAsync(pageNumber, listName, Context, userId);
            return View(viewModel);
        }

        // POST: /platform/filterList
        [HttpPost]
        [Route("filterList/{listName=opentickets}/{page:int?}")]
        public async Task<ActionResult> FilterList(
            string listName,
            int pageSize,
            string ticketStatus,
            string owner,
            string assignedTo,
            string category,
            string liveDateRange = null)
        {
            var uId = Context.SecurityProvider.CurrentUserId;
            var userSetting = await Context.UserSettingsManager.GetSettingsForUserAsync(uId);
            var currentListSetting = userSetting.GetUserListSettingByName(listName);

            currentListSetting.ModifyFilterSettings(pageSize, ticketStatus, owner, assignedTo, category, liveDateRange);
            await Context.SaveChangesAsync();

            return RedirectToAction("Tickets", new { listName = listName });
        }

        // GET: /platform/ticket/new
        [Route("ticket/new")]
        public ActionResult TicketNew()
        {
            return View();
        }

        // GET: /platform/ticket/details/{id}
        [Route("ticket/details/{id:int?}")]
        [Route("ticket/{id:int?}")]
        public async Task<ActionResult> TicketDetails(int? id)
        {
            Ticket ticket = null;
            if (id.HasValue)
            {
                ticket = await Context.Tickets.Include(t => t.TicketSubscribers).Include(t => t.TicketEvents).FirstOrDefaultAsync(t => t.TicketId == id.Value);
            }
            if (ticket == null)
            {
                ticket = await Context.Tickets.Include(t => t.TicketSubscribers).Include(t => t.TicketEvents).OrderByDescending(t => t.TicketId).FirstOrDefaultAsync();
            }

            if (ticket == null)
            {
                return RedirectToAction("Tickets");
            }

            var subTasks = await Context.Tickets.Where(t => t.ParentTicketId == ticket.TicketId).OrderByDescending(t => t.CreatedDate).ToListAsync();
            ViewBag.SubTasks = subTasks;

            return View(ticket);
        }

        // POST: /platform/ticket/add-comment
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Route("ticket/add-comment")]
        public async Task<ActionResult> AddComment(int ticketId, string comment)
        {
            if (!string.IsNullOrWhiteSpace(comment))
            {
                var actionFn = Context.TicketActions.AddComment(comment);
                var ticket = await Context.Tickets.FindAsync(ticketId);
                if (ticket != null)
                {
                    actionFn(ticket);
                    await Context.SaveChangesAsync();
                }
            }
            return RedirectToAction("TicketDetails", new { id = ticketId });
        }

        // GET: /platform/admin/projects
        [Route("admin/projects")]
        public ActionResult AdminProjects()
        {
            return View();
        }

        // GET: /platform/admin/modules
        [Route("admin/modules")]
        public ActionResult AdminModules()
        {
            return View();
        }

        // GET: /platform/admin/users
        [Route("admin/users")]
        public ActionResult AdminUsers()
        {
            return View();
        }

        // GET: /platform/admin/roles
        [Route("admin/roles")]
        public ActionResult AdminRoles()
        {
            return View();
        }

        // GET: /platform/admin/settings
        [Route("admin/settings")]
        public ActionResult AdminSettings()
        {
            return View();
        }
    }
}