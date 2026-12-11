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
using System.Linq;
using TicketDesk.Localization.Domain;


namespace TicketDesk.Domain.Model
{

    /// <summary>
    /// Represents a user's settings for a particular list view
    /// </summary>
    public class UserTicketListSetting
    {
        private string listDisplayName;

        /// <summary>
        /// Initializes a new instance of the <see cref="UserTicketListSetting"/> class.
        /// </summary>
        /// <remarks>
        /// Required for serialization by the profile provider 
        /// </remarks>
        public UserTicketListSetting()
        { }


        /// <summary>
        /// Initializes a new instance of the <see cref="UserTicketListSetting" /> class with a default sort and filter.
        /// </summary>
        /// <param name="listName">Name of the list.</param>
        /// <param name="listDisplayName">Display name of the list.</param>
        /// <param name="listMenuDisplayOrder">The list menu display order.</param>
        /// <param name="includeClosedTickets">if set to <c>true</c> [include closed tickets].</param>
        public UserTicketListSetting(string listName, string listDisplayName, int listMenuDisplayOrder, bool includeClosedTickets)
        {
            ListName = listName;
            ListDisplayName = listDisplayName;
            ListMenuDisplayOrder = listMenuDisplayOrder;
            SortColumns = new List<UserTicketListSortColumn>();
            SortColumns.Add(new UserTicketListSortColumn("LastUpdateDate", ColumnSortDirection.Descending));
            FilterColumns = new List<UserTicketListFilterColumn>();
            if (!includeClosedTickets)
            {
                FilterColumns.Add(new UserTicketListFilterColumn("Tickets.TicketStatus", true, "Active,MoreInfo,Resolved"));
            }

            
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="UserTicketListSetting" /> class.
        /// </summary>
        /// <param name="listName">Name of the list.</param>
        /// <param name="listDisplayName">Display name of the list.</param>
        /// <param name="listMenuDisplayOrder">The list menu display order.</param>
        /// <param name="itemsPerPage">The items per page.</param>
        /// <param name="sortColumns">The sort columns.</param>
        /// <param name="filterColumns">The filter columns.</param>
        /// <param name="disabledFilterColumnNames">The disabled filter column names.</param>
        public UserTicketListSetting(string listName, string listDisplayName, int listMenuDisplayOrder, int itemsPerPage, List<UserTicketListSortColumn> sortColumns, List<UserTicketListFilterColumn> filterColumns, List<string> disabledFilterColumnNames)
        {
            ListName = listName;
            ListDisplayName = listDisplayName;
            ListMenuDisplayOrder = listMenuDisplayOrder;
            ItemsPerPage = itemsPerPage;
            SortColumns = sortColumns;
            FilterColumns = filterColumns;
            DisabledFilterColumnNames = (disabledFilterColumnNames) ?? new List<string>();
        }

        /// <summary>
        /// Gets the name of the list view.
        /// </summary>
        /// <value>The name of the list view.</value>
        public string ListName { get; set; }

        /// <summary>
        /// Gets or sets the display name of the list view.
        /// </summary>
        /// <value>The display name of the list view.</value>
        public string ListDisplayName {
            get {
                if (DefaultListName.ContainsKey(this.ListName))
                    return DefaultListName[this.ListName];
                else
                    return this.listDisplayName;
            }
            set {
                this.listDisplayName = value;
            }
        }

        /// <summary>
        /// Gets or sets the list display order.
        /// </summary>
        /// <value>The list display order.</value>
        public int ListMenuDisplayOrder { get; set; }

        /// <summary>
        /// Gets or sets the items per page.
        /// </summary>
        /// <value>The items per page.</value>
        public int ItemsPerPage { get; set; }

        /// <summary>
        /// Gets or sets the sort columns.
        /// </summary>
        /// <value>The sort columns in the order they should be sorted by.</value>
        public ICollection<UserTicketListSortColumn> SortColumns { get; set; }

        /// <summary>
        /// Gets or sets the filter columns.
        /// </summary>
        /// <value>The filter columns.</value>
        public ICollection<UserTicketListFilterColumn> FilterColumns { get; set; }

        /// <summary>
        /// Gets or sets the disabled filter column names.
        /// </summary>
        /// <value>The disabled filter column names.</value>
        public IEnumerable<string> DisabledFilterColumnNames { get; set; }

        /// <summary>
        /// Modifies the filter settings.
        /// </summary>
        /// <param name="pageSize">Number of items to display on a single page.</param>
        /// <param name="ticketStatus">The current status filter setting.</param>
        /// <param name="owner">The owner filter setting.</param>
        /// <param name="assignedTo">The assigned to filter setting.</param>
        public void ModifyFilterSettings(int pageSize, string ticketStatus, string owner, string assignedTo, string category, string priority = null, string liveDateRange = null)
        {
            ItemsPerPage = pageSize;

            if (ListName != "historytickets")
            {
                FilterColumns.ChangeTicketStatusFilter(ticketStatus);
            }
            FilterColumns.ChangePriorityFilter(priority);
            if (ListName != "mytickets" && !string.IsNullOrEmpty(owner))
            {
                FilterColumns.ChangeOwnerFilter(owner);
            }
            if (ListName != "unassigned" && ListName != "assignedToMe" && !string.IsNullOrEmpty(assignedTo))
            {
                FilterColumns.ChangeAssignedFilter(assignedTo);
            }
            FilterColumns.ChangeCategoryFilter(category);

            if (liveDateRange != null && ListName == "livetickets")
            {
                var fColumn = FilterColumns.FirstOrDefault(fc => fc.ColumnName == "LiveDateRange");
                if (fColumn == null)
                {
                    fColumn = new UserTicketListFilterColumn("LiveDateRange")
                    {
                        ColumnValueType = typeof(string)
                    };
                    FilterColumns.Add(fColumn);
                }
                fColumn.UseEqualityComparison = true;
                fColumn.ColumnValue = liveDateRange;
            }
        }

        

        internal static List<UserTicketListSetting> GetDefaultListSettings(string userId, bool isHelpDeskUserOrAdmin)
        {
            
            var settings = new List<UserTicketListSetting>();

            var disableStatusColumn = new List<string> { "TicketStatus" };
            var disableOwnerColumn = new List<string> { "Owner" };
            var disableAssignedColumn  = new List<string> { "AssignedTo" };

            var disOrder = 0;

            if (isHelpDeskUserOrAdmin)
            {
                var unassignedSortColumns = new List<UserTicketListSortColumn>();
                var unassignedFilterColumns = new List<UserTicketListFilterColumn>();
                // TODO: Added By Vishnu 30-10-2026 - Default sort TicketId Ascending for clean min-to-max order
                unassignedSortColumns.Add(new UserTicketListSortColumn("TicketId", ColumnSortDirection.Ascending));
                unassignedFilterColumns.Add(new UserTicketListFilterColumn("AssignedTo", null, null, typeof(string)));
                settings.Add(new UserTicketListSetting("unassigned", DefaultListName["unassigned"], disOrder++, 12, unassignedSortColumns, unassignedFilterColumns, disableAssignedColumn));

                var assignedToMeSortColumns = new List<UserTicketListSortColumn>();
                var assignedToMeFilterColumns = new List<UserTicketListFilterColumn>();
                // TODO: Added By Vishnu 30-10-2026 - Default sort TicketId Ascending
                assignedToMeSortColumns.Add(new UserTicketListSortColumn("TicketId", ColumnSortDirection.Ascending));
                assignedToMeFilterColumns.Add(new UserTicketListFilterColumn("AssignedTo", true, userId));
                settings.Add(new UserTicketListSetting("assignedToMe", DefaultListName["assignedToMe"], disOrder++, 12, assignedToMeSortColumns, assignedToMeFilterColumns, disableAssignedColumn));
            }

            var mySortColumns = new List<UserTicketListSortColumn>();
            var myFilterColumns = new List<UserTicketListFilterColumn>();
            // TODO: Added By Vishnu 30-10-2026 - Default sort TicketId Ascending
            mySortColumns.Add(new UserTicketListSortColumn("TicketId", ColumnSortDirection.Ascending));
            myFilterColumns.Add(new UserTicketListFilterColumn("Owner", true, userId));
            settings.Add(new UserTicketListSetting("mytickets", DefaultListName["mytickets"], disOrder++, 12, mySortColumns, myFilterColumns, disableOwnerColumn));


            var openSortColumns = new List<UserTicketListSortColumn>();
            var openFilterColumns = new List<UserTicketListFilterColumn>();
            // TODO: Added By Vishnu 29-10-2026 - Changed default sort for opentickets from TicketStatus/Date to TicketId Ascending (min to max)
            openSortColumns.Add(new UserTicketListSortColumn("TicketId", ColumnSortDirection.Ascending));
            settings.Add(new UserTicketListSetting("opentickets", DefaultListName["opentickets"], disOrder++, 12, openSortColumns, openFilterColumns, new List<string>()));


            var historyticketsSortColumns = new List<UserTicketListSortColumn>();
            var historyticketsFilterColumns = new List<UserTicketListFilterColumn>();
            historyticketsSortColumns.Add(new UserTicketListSortColumn("TicketId", ColumnSortDirection.Descending));
            historyticketsFilterColumns.Add(new UserTicketListFilterColumn("TicketStatus", true, TicketStatus.Closed));

            settings.Add(new UserTicketListSetting("historytickets", DefaultListName["historytickets"], disOrder++, 12, historyticketsSortColumns, historyticketsFilterColumns, disableStatusColumn));

            var liveticketsSortColumns = new List<UserTicketListSortColumn>();
            var liveticketsFilterColumns = new List<UserTicketListFilterColumn>();
            liveticketsSortColumns.Add(new UserTicketListSortColumn("TicketId", ColumnSortDirection.Ascending));
            settings.Add(new UserTicketListSetting("livetickets", DefaultListName["livetickets"], disOrder++, 12, liveticketsSortColumns, liveticketsFilterColumns, disableStatusColumn));

            var holdticketsSortColumns = new List<UserTicketListSortColumn>();
            var holdticketsFilterColumns = new List<UserTicketListFilterColumn>();
            holdticketsSortColumns.Add(new UserTicketListSortColumn("TicketId", ColumnSortDirection.Ascending));
            holdticketsFilterColumns.Add(new UserTicketListFilterColumn("TicketStatus", true, TicketStatus.Hold));
            settings.Add(new UserTicketListSetting("holdtickets", DefaultListName["holdtickets"], disOrder, 12, holdticketsSortColumns, holdticketsFilterColumns, disableStatusColumn));

            return settings;
        }

        internal static IDictionary<string, string> DefaultListName
        {
            get
            {
                return new Dictionary<string, string>()
                {
                    {
                        "unassigned",
                        Strings.DefaultListNameUnassigned
                    },
                    {
                        "assignedToMe",
                        Strings.DefaultListNameAssignedToMe
                    },
                    {
                        "mytickets",
                        Strings.DefaultListNameMyTickets
                     },
                    {
                        "opentickets",
                        Strings.DefaultListNameOpenTickets
                     },
                    {
                        "historytickets",
                        Strings.DefaultListNameHistoryTickets
                     },
                    {
                        "livetickets",
                        Strings.DefaultListNameLive
                     },
                    {
                        "holdtickets",
                        "Hold Tickets"
                     }
                };
            }
        }

       
    }
}

