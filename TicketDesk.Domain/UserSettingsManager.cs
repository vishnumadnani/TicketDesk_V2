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
using System.Data.Entity;
using System.Linq;
using System.Threading.Tasks;
using TicketDesk.Domain.Model;

namespace TicketDesk.Domain
{
    public class UserSettingsManager
    {
        private TdDomainContext Context { get; set; }
        public UserSettingsManager(TdDomainContext context)
        {
            Context = context;
        }

        public async Task ResetAllListSettingsForUserAsync(string userId)
        {
            var settings = await GetSettingsForUserAsync(userId);
            
            settings.ListSettings = new UserTicketListSettingsCollection
            {
                    UserTicketListSetting.GetDefaultListSettings(userId, Context.SecurityProvider.IsTdHelpDeskUser|| Context.SecurityProvider.IsTdAdministrator)
            };
        }

        public async Task<UserSetting> GetSettingsForUserAsync(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                return UserSetting.GetDefaultSettingsForUser("anonymous", false);
            }

            var isHelpDeskUser = Context.SecurityProvider != null &&
                                   (Context.SecurityProvider.IsTdHelpDeskUser || Context.SecurityProvider.IsTdAdministrator);
            var settings = await Context.UserSettings.FindAsync(userId);
            //ensure settings exist
            if (settings == null)
            {
                settings = UserSetting.GetDefaultSettingsForUser(userId, isHelpDeskUser);
                await AddOrUpdateSettingsForUser(settings);
                await Context.SaveChangesAsync();
            }
            //ensure that the user has all required lists for their role, if not blow away list settings and recreate
            else if (!settings.ListSettings.HasRequiredDefaultListSettings(isHelpDeskUser))
            {
                settings.ListSettings = new UserTicketListSettingsCollection
                {
                    UserTicketListSetting.GetDefaultListSettings(userId, isHelpDeskUser)
                };
                await Context.SaveChangesAsync();
            }
            return settings;
        }

        public async Task AddOrUpdateSettingsForUser(UserSetting settings)
        {
            if (settings == null || string.IsNullOrWhiteSpace(settings.UserId))
            {
                return;
            }
            var existing = await Context.UserSettings.FindAsync(settings.UserId);
            if (existing != null)
            {
                existing.ListSettings = settings.ListSettings;
                existing.SelectedProjectId = settings.SelectedProjectId;
                existing.SelectedProjectIds = settings.SelectedProjectIds;
                Context.Entry(existing).State = EntityState.Modified;
            }
            else
            {
                Context.UserSettings.Add(settings);
            }
        }

        public async Task<ICollection<UserTicketListSetting>> GetUserListSettingsAsync(string userId)
        {
            var settings = await GetSettingsForUserAsync(userId);
            return settings.ListSettings;
        }

        public async Task<UserTicketListSetting> GetUserListSettingByNameAsync(string listName, string userId)
        {
            var settings = await GetSettingsForUserAsync(userId);
            return settings.GetUserListSettingByName(listName);
        }

        public async Task<List<int>> GetUserSelectedProjectIdsAsync(TdDomainContext context, string userId)
        {
            var settings = await GetSettingsForUserAsync(userId);
            if (settings == null)
            {
                return new List<int>();
            }

            if (!string.IsNullOrWhiteSpace(settings.SelectedProjectIds))
            {
                if (settings.SelectedProjectIds == "-1" || settings.SelectedProjectIds.Equals("none", StringComparison.OrdinalIgnoreCase))
                {
                    return new List<int> { -1 };
                }
                return settings.SelectedProjectIds
                    .Split(new[] { ',' }, System.StringSplitOptions.RemoveEmptyEntries)
                    .Select(s => { int id; return int.TryParse(s.Trim(), out id) ? id : 0; })
                    .Where(id => id != 0)
                    .ToList();
            }

            if (settings.SelectedProjectId.HasValue)
            {
                if (settings.SelectedProjectId.Value == -1)
                {
                    return new List<int> { -1 };
                }
                if (settings.SelectedProjectId.Value > 0)
                {
                    return new List<int> { settings.SelectedProjectId.Value };
                }
            }

            return new List<int>();
        }

        public async Task UpdateUserSelectedProjectAsync(int projectId, string userId)
        {
            var settings = await GetSettingsForUserAsync(userId);
            if (settings != null)
            {
                settings.SelectedProjectId = projectId == 0 ? (int?)null : projectId;
                settings.SelectedProjectIds = projectId == 0 ? "" : projectId.ToString();
            }
        }

        public async Task UpdateUserSelectedProjectIdsAsync(string projectIds, string userId)
        {
            var settings = await GetSettingsForUserAsync(userId);
            if (settings != null)
            {
                if (string.IsNullOrWhiteSpace(projectIds) || projectIds == "0")
                {
                    settings.SelectedProjectId = null;
                    settings.SelectedProjectIds = "";
                }
                else if (projectIds == "-1" || projectIds.Equals("none", StringComparison.OrdinalIgnoreCase))
                {
                    settings.SelectedProjectId = -1;
                    settings.SelectedProjectIds = "-1";
                }
                else
                {
                    var ids = projectIds
                        .Split(new[] { ',' }, System.StringSplitOptions.RemoveEmptyEntries)
                        .Select(s => { int id; return int.TryParse(s.Trim(), out id) ? id : 0; })
                        .Where(id => id > 0)
                        .ToList();

                    if (ids.Count == 0)
                    {
                        settings.SelectedProjectId = null;
                        settings.SelectedProjectIds = "";
                    }
                    else
                    {
                        settings.SelectedProjectIds = string.Join(",", ids);
                        settings.SelectedProjectId = ids.Count == 1 ? (int?)ids[0] : null;
                    }
                }
            }
        }

    }
}
