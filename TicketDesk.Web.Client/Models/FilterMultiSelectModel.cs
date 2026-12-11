using System.Collections.Generic;
using System.Web.Mvc;

namespace TicketDesk.Web.Client.Models
{
    public class FilterMultiSelectModel
    {
        public string InputName { get; set; }
        public string LabelText { get; set; }
        public IEnumerable<SelectListItem> Items { get; set; }
        public List<string> SelectedValues { get; set; }
        public bool IsDisabled { get; set; }
        public string AllOptionValue { get; set; }
        public string AllOptionText { get; set; }

        public FilterMultiSelectModel()
        {
            SelectedValues = new List<string>();
            Items = new List<SelectListItem>();
            AllOptionValue = "ALL";
            AllOptionText = "-- All --";
        }
    }
}
