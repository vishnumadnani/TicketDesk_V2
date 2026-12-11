using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Threading.Tasks;
using System.Web;
using Microsoft.AspNet.Identity;

namespace TicketDesk.Domain.Model
{
    public static class ProjectExtensions
    {
        private static string GetKey(string userId)
        {
            return "TD_SelectedProjectIds_" + (userId ?? "default");
        }

        public static async Task<int> GetUserSelectedProjectIdAsync(this UserSettingsManager userSettingsManager, TdDomainContext context, string userId = null)
        {
            var selectedIds = await userSettingsManager.GetUserSelectedProjectIdsAsync(context, userId);
            return selectedIds.Count == 1 ? selectedIds[0] : 0;
        }

        public static async Task<List<int>> GetUserSelectedProjectIdsAsync(this UserSettingsManager userSettingsManager, TdDomainContext context, string userId = null)
        {
            if (string.IsNullOrEmpty(userId))
            {
                userId = context.SecurityProvider?.CurrentUserId ?? HttpContext.Current?.User?.Identity?.GetUserId();
            }

            string key = GetKey(userId);
            string csv = null;

            if (HttpContext.Current != null)
            {
                if (HttpContext.Current.Session != null && HttpContext.Current.Session[key] != null)
                {
                    csv = HttpContext.Current.Session[key].ToString();
                }
                else
                {
                    var cookie = HttpContext.Current.Request.Cookies[key];
                    if (cookie != null && !string.IsNullOrWhiteSpace(cookie.Value))
                    {
                        csv = HttpContext.Current.Request.Cookies[key].Value;
                    }
                }
            }

            if (string.IsNullOrWhiteSpace(csv))
            {
                try
                {
                    var settings = await userSettingsManager.GetSettingsForUserAsync(userId);
                    csv = settings?.SelectedProjectIds;

                    if (string.IsNullOrWhiteSpace(csv) && settings?.SelectedProjectId.HasValue == true && settings.SelectedProjectId.Value > 0)
                    {
                        csv = settings.SelectedProjectId.Value.ToString();
                    }
                }
                catch { }
            }

            if (!string.IsNullOrWhiteSpace(csv) && csv.Trim() != "0")
            {
                return csv.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                          .Select(s => int.TryParse(s.Trim(), out var id) ? id : 0)
                          .Where(id => id > 0)
                          .Distinct()
                          .ToList();
            }

            return new List<int>();
        }

        public static async Task UpdateUserSelectedProjectAsync(this UserSettingsManager userSettingsManager, int projectId, string userId)
        {
            await userSettingsManager.UpdateUserSelectedProjectIdsAsync(projectId.ToString(), userId);
        }

        public static async Task UpdateUserSelectedProjectIdsAsync(this UserSettingsManager userSettingsManager, string projectIdsCsv, string userId)
        {
            if (string.IsNullOrEmpty(userId))
            {
                userId = HttpContext.Current?.User?.Identity?.GetUserId();
            }

            var val = string.IsNullOrWhiteSpace(projectIdsCsv) ? "0" : projectIdsCsv;
            string key = GetKey(userId);

            if (HttpContext.Current != null)
            {
                if (HttpContext.Current.Session != null)
                {
                    HttpContext.Current.Session[key] = val;
                }

                var cookie = new HttpCookie(key, val)
                {
                    Expires = DateTime.Now.AddDays(30),
                    Path = "/"
                };
                HttpContext.Current.Response.Cookies.Add(cookie);
            }

            try
            {
                var settings = await userSettingsManager.GetSettingsForUserAsync(userId);
                settings.SelectedProjectIds = val;
                if (int.TryParse(val, out var singleId))
                {
                    settings.SelectedProjectId = singleId;
                }
                else
                {
                    settings.SelectedProjectId = 0;
                }
            }
            catch { }
        }
    }
}