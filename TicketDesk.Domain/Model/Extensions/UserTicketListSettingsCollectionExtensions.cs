using System.Linq;

namespace TicketDesk.Domain.Model
{
    public static class UserTicketListSettingsCollectionExtensions
    {

        internal static bool HasRequiredDefaultListSettings(this UserTicketListSettingsCollection listSettings, bool isHelpDeskOrAdmin)
        {
            if (listSettings == null || !listSettings.Any())
            {
                return false;
            }
            var hasLists = true;
            if (isHelpDeskOrAdmin)
            {
                hasLists =
                    listSettings.Any(s => s.ListName == "unassigned") ||
                    listSettings.Any(s => s.ListName == "assignedToMe");
            }
            return
                hasLists &&
                listSettings.Any(s => s.ListName == "mytickets") &&
                listSettings.Any(s => s.ListName == "historytickets") &&
                listSettings.Any(s => s.ListName == "livetickets") &&
                listSettings.Any(s => s.ListName == "holdtickets");
        }
    }
}
