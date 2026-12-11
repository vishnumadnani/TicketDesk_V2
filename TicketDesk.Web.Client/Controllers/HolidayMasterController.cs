using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Web.Mvc;
using TicketDesk.Domain;
using TicketDesk.Domain.Model;
using TicketDesk.Web.Client.Infrastructure.Filters;
using TicketDesk.Web.Identity;
using TicketDesk.Web.Identity.Model;

namespace TicketDesk.Web.Client.Controllers
{
    [VgAuthorization]
    [RoutePrefix("admin/holiday-master")]
    [Route("{action=index}")]
    public class HolidayMasterController : Controller
    {
        private TdDomainContext Context { get; set; }
        private TicketDeskUserManager UserManager { get; set; }

        public HolidayMasterController(TdDomainContext context, TicketDeskUserManager userManager)
        {
            Context = context;
            UserManager = userManager;
        }

        // GET: admin/holiday-master
        public ActionResult Index()
        {
            return View();
        }

        // GET: admin/holiday-master/get-holidays
        [HttpGet]
        [Route("get-holidays")]
        public async Task<JsonResult> GetHolidays(int year, int month)
        {
            try
            {
                var startDate = new DateTime(year, month, 1);
                var endDate = startDate.AddMonths(1).AddDays(-1);

                List<Mst_Holiday> list = new List<Mst_Holiday>();
                try
                {
                    list = await Context.Mst_Holidays
                        .Where(h => h.IsActive)
                        .ToListAsync();
                }
                catch
                {
                    // Table might not exist yet; gracefully fallback
                }

                var expandedList = new List<object>();
                foreach (var h in list)
                {
                    int daySpan = Math.Max(1, (int)Math.Ceiling(h.Days));
                    for (int i = 0; i < daySpan; i++)
                    {
                        var curDate = h.HolidayDate.Date.AddDays(i);
                        if (curDate >= startDate && curDate <= endDate)
                        {
                            expandedList.Add(new
                            {
                                id = h.Id,
                                date = curDate.ToString("yyyy-MM-dd"),
                                displayDate = curDate.ToString("dd MMM yyyy"),
                                typeName = h.TypeName,
                                days = h.Days,
                                isActive = h.IsActive,
                                startDate = h.HolidayDate.ToString("yyyy-MM-dd")
                            });
                        }
                    }
                }

                // Fetch Approved Employee Leaves for this month
                var approvedLeaves = new List<object>();
                try
                {
                    var leaves = await Context.LeaveApplications
                        .Where(l => l.Status == "Approved" && l.FromDate <= endDate && l.ToDate >= startDate)
                        .ToListAsync();

                    var dateEmployeeMap = new Dictionary<string, List<string>>();

                    foreach (var l in leaves)
                    {
                        var empName = !string.IsNullOrWhiteSpace(l.EmployeeName) ? l.EmployeeName.Trim() : "Employee";
                        for (var d = l.FromDate.Date; d <= l.ToDate.Date; d = d.AddDays(1))
                        {
                            if (d >= startDate && d <= endDate)
                            {
                                var dateStr = d.ToString("yyyy-MM-dd");
                                if (!dateEmployeeMap.ContainsKey(dateStr))
                                {
                                    dateEmployeeMap[dateStr] = new List<string>();
                                }
                                if (!dateEmployeeMap[dateStr].Contains(empName, StringComparer.OrdinalIgnoreCase))
                                {
                                    dateEmployeeMap[dateStr].Add(empName);
                                }
                            }
                        }
                    }

                    foreach (var kvp in dateEmployeeMap)
                    {
                        approvedLeaves.Add(new
                        {
                            date = kvp.Key,
                            employees = string.Join(", ", kvp.Value),
                            count = kvp.Value.Count
                        });
                    }
                }
                catch
                {
                    // Fallback if table doesn't exist
                }

                // Get Indian Festivals for this month
                var indianFestivals = GetIndianFestivalsForMonth(year, month);

                return Json(new { success = true, data = expandedList, indianFestivals = indianFestivals, approvedLeaves = approvedLeaves }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.GetBaseException().Message }, JsonRequestBehavior.AllowGet);
            }
        }

        // POST: admin/holiday-master/save-holiday
        [HttpPost]
        [Route("save-holiday")]
        public async Task<JsonResult> SaveHoliday(int id, string holidayDate, string typeName, decimal days, bool isActive)
        {
            try
            {
                DateTime parsedDate;
                string[] formats = { "yyyy-MM-dd", "dd/MM/yyyy", "d/M/yyyy" };
                if (!DateTime.TryParseExact(holidayDate, formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out parsedDate))
                {
                    if (!DateTime.TryParse(holidayDate, out parsedDate))
                    {
                        return Json(new { success = false, message = "Invalid holiday date format." });
                    }
                }

                parsedDate = parsedDate.Date;
                days = Math.Max(1, Math.Round(days));

                if (id == 0)
                {
                    var existing = await Context.Mst_Holidays.FirstOrDefaultAsync(h => h.HolidayDate == parsedDate);
                    if (existing != null)
                    {
                        existing.TypeName = typeName;
                        existing.Days = days;
                        existing.IsActive = isActive;
                    }
                    else
                    {
                        var newHoliday = new Mst_Holiday
                        {
                            HolidayDate = parsedDate,
                            TypeName = string.IsNullOrWhiteSpace(typeName) ? "Fullday" : typeName,
                            Days = days,
                            IsActive = isActive,
                            CreatedDate = DateTime.Now
                        };
                        Context.Mst_Holidays.Add(newHoliday);
                    }
                }
                else
                {
                    var existing = await Context.Mst_Holidays.FindAsync(id);
                    if (existing != null)
                    {
                        existing.HolidayDate = parsedDate;
                        existing.TypeName = string.IsNullOrWhiteSpace(typeName) ? "Fullday" : typeName;
                        existing.Days = days;
                        existing.IsActive = isActive;
                    }
                }

                await Context.SaveChangesAsync();
                return Json(new { success = true, message = "Holiday saved successfully." });
            }
            catch (Exception ex)
            {
                var msg = ex.GetBaseException() != null ? ex.GetBaseException().Message : ex.Message;
                return Json(new { success = false, message = msg });
            }
        }

        // POST: admin/holiday-master/delete-holiday
        [HttpPost]
        [Route("delete-holiday")]
        public async Task<JsonResult> DeleteHoliday(int id)
        {
            try
            {
                var existing = await Context.Mst_Holidays.FindAsync(id);
                if (existing != null)
                {
                    Context.Mst_Holidays.Remove(existing);
                    await Context.SaveChangesAsync();
                }
                return Json(new { success = true, message = "Holiday deleted successfully." });
            }
            catch (Exception ex)
            {
                var msg = ex.GetBaseException() != null ? ex.GetBaseException().Message : ex.Message;
                return Json(new { success = false, message = msg });
            }
        }

        // POST: admin/holiday-master/sync-indian-holidays
        [HttpPost]
        [Route("sync-indian-holidays")]
        public async Task<JsonResult> SyncIndianHolidays(int year)
        {
            try
            {
                var festivalList = GetIndianFestivalsForYear(year);
                int addedCount = 0;

                foreach (var f in festivalList)
                {
                    var date = f.Date;
                    var existing = await Context.Mst_Holidays.FirstOrDefaultAsync(h => h.HolidayDate == date);
                    if (existing == null)
                    {
                        Context.Mst_Holidays.Add(new Mst_Holiday
                        {
                            HolidayDate = date,
                            TypeName = f.Name,
                            Days = 1.00m,
                            IsActive = true,
                            CreatedDate = DateTime.Now
                        });
                        addedCount++;
                    }
                }

                await Context.SaveChangesAsync();
                return Json(new { success = true, message = $"Successfully synced {addedCount} Indian festivals & holidays for {year}." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        // GET: admin/holiday-master/get-user-saturday-policies
        [HttpGet]
        [Route("get-user-saturday-policies")]
        public async Task<JsonResult> GetUserSaturdayPolicies()
        {
            try
            {
                List<TicketDeskUser> users = new List<TicketDeskUser>();
                if (UserManager != null && UserManager.Users != null)
                {
                    users = await UserManager.Users.OrderBy(u => u.DisplayName).ToListAsync();
                }

                if (users == null || users.Count == 0)
                {
                    using (var idCtx = new TdIdentityContext())
                    {
                        users = await idCtx.Users.OrderBy(u => u.DisplayName).ToListAsync();
                    }
                }

                var userSettings = await Context.Set<UserSetting>().ToListAsync();

                var list = users.Select(u => {
                    var setting = userSettings.FirstOrDefault(s => s.UserId == u.Id);
                    int mode = (setting != null && setting.SatOffMode.HasValue) ? (int)setting.SatOffMode.Value : 2; // Default 2 = 2nd & 4th Off
                    return new
                    {
                        userId = u.Id,
                        displayName = string.IsNullOrWhiteSpace(u.DisplayName) ? u.UserName : u.DisplayName,
                        email = u.Email ?? u.UserName,
                        satOffMode = mode
                    };
                }).ToList();

                return Json(new { success = true, data = list }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                var msg = ex.GetBaseException() != null ? ex.GetBaseException().Message : ex.Message;
                return Json(new { success = false, message = msg }, JsonRequestBehavior.AllowGet);
            }
        }

        public class SatPolicyUpdateDto
        {
            public string UserId { get; set; }
            public int SatOffMode { get; set; }
        }

        // POST: admin/holiday-master/save-user-saturday-policies
        [HttpPost]
        [Route("save-user-saturday-policies")]
        public async Task<JsonResult> SaveUserSaturdayPolicies(List<SatPolicyUpdateDto> updates)
        {
            try
            {
                if (updates != null && updates.Count > 0)
                {
                    var userSettings = await Context.Set<UserSetting>().ToListAsync();
                    foreach (var up in updates)
                    {
                        var setting = userSettings.FirstOrDefault(s => s.UserId == up.UserId);
                        if (setting == null)
                        {
                            setting = UserSetting.GetDefaultSettingsForUser(up.UserId, false);
                            setting.SatOffMode = (byte)up.SatOffMode;
                            Context.Set<UserSetting>().Add(setting);
                        }
                        else
                        {
                            setting.SatOffMode = (byte)up.SatOffMode;
                        }
                    }
                    await Context.SaveChangesAsync();
                }
                return Json(new { success = true, message = "Saturday off policies saved successfully." });
            }
            catch (Exception ex)
            {
                var msg = ex.GetBaseException() != null ? ex.GetBaseException().Message : ex.Message;
                return Json(new { success = false, message = msg });
            }
        }

        // Dynamic Google Indian Holidays iCal (.ics) Feed Fetcher with In-Memory Caching
        private static List<IndianFestivalItem> _cachedFestivals = null;
        private static DateTime _cacheLastUpdated = DateTime.MinValue;
        private static readonly object _cacheLock = new object();

        private class IndianFestivalItem
        {
            public DateTime Date { get; set; }
            public string Name { get; set; }
            public string Category { get; set; }
        }

        private List<IndianFestivalItem> GetIndianFestivalsForYear(int year)
        {
            List<IndianFestivalItem> allFestivals = GetOrFetchIndianFestivals();
            return allFestivals.Where(f => f.Date.Year == year).ToList();
        }

        private List<object> GetIndianFestivalsForMonth(int year, int month)
        {
            List<IndianFestivalItem> allFestivals = GetOrFetchIndianFestivals();
            return allFestivals
                .Where(f => f.Date.Year == year && f.Date.Month == month)
                .Select(f => new
                {
                    date = f.Date.ToString("yyyy-MM-dd"),
                    name = f.Name,
                    category = f.Category
                })
                .ToList<object>();
        }

        private List<IndianFestivalItem> GetOrFetchIndianFestivals()
        {
            lock (_cacheLock)
            {
                if (_cachedFestivals != null && (DateTime.Now - _cacheLastUpdated).TotalHours < 24)
                {
                    return _cachedFestivals;
                }

                try
                {
                    string googleIcsUrl = "https://calendar.google.com/calendar/ical/en.indian%23holiday%40group.v.calendar.google.com/public/basic.ics";
                    using (var client = new System.Net.WebClient())
                    {
                        client.Encoding = System.Text.Encoding.UTF8;
                        string csData = client.DownloadString(googleIcsUrl);

                        var parsedList = ParseIcalEvents(csData);
                        if (parsedList != null && parsedList.Count > 0)
                        {
                            _cachedFestivals = parsedList;
                            _cacheLastUpdated = DateTime.Now;
                            return _cachedFestivals;
                        }
                    }
                }
                catch
                {
                    // Fallback to cached copy if offline
                    if (_cachedFestivals != null)
                    {
                        return _cachedFestivals;
                    }
                }

                return new List<IndianFestivalItem>();
            }
        }

        private List<IndianFestivalItem> ParseIcalEvents(string icsData)
        {
            var result = new List<IndianFestivalItem>();
            if (string.IsNullOrWhiteSpace(icsData)) return result;

            string[] lines = icsData.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);
            string currentSummary = null;
            string currentDateStr = null;
            bool inEvent = false;

            foreach (var line in lines)
            {
                if (line.StartsWith("BEGIN:VEVENT", StringComparison.OrdinalIgnoreCase))
                {
                    inEvent = true;
                    currentSummary = null;
                    currentDateStr = null;
                }
                else if (line.StartsWith("END:VEVENT", StringComparison.OrdinalIgnoreCase))
                {
                    if (inEvent && !string.IsNullOrEmpty(currentDateStr) && !string.IsNullOrEmpty(currentSummary))
                    {
                        DateTime eventDate;
                        // Format: DTSTART;VALUE=DATE:20260126 or DTSTART:20260126T...
                        string rawDate = currentDateStr;
                        if (rawDate.Contains(":"))
                        {
                            rawDate = rawDate.Substring(rawDate.LastIndexOf(':') + 1);
                        }
                        if (rawDate.Length >= 8)
                        {
                            rawDate = rawDate.Substring(0, 8);
                        }

                        if (DateTime.TryParseExact(rawDate, "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out eventDate))
                        {
                            string category = "Festival";
                            if (currentSummary.ToLower().Contains("jayanti")) category = "Jayanti";
                            else if (currentSummary.ToLower().Contains("day") || currentSummary.ToLower().Contains("republic") || currentSummary.ToLower().Contains("independence")) category = "National";

                            result.Add(new IndianFestivalItem
                            {
                                Date = eventDate.Date,
                                Name = currentSummary.Trim(),
                                Category = category
                            });
                        }
                    }
                    inEvent = false;
                }
                else if (inEvent)
                {
                    if (line.StartsWith("SUMMARY:", StringComparison.OrdinalIgnoreCase))
                    {
                        currentSummary = line.Substring(8);
                    }
                    else if (line.StartsWith("DTSTART", StringComparison.OrdinalIgnoreCase))
                    {
                        currentDateStr = line;
                    }
                }
            }

            return result;
        }
    }
}
