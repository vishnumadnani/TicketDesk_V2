using System;
using System.Collections.Generic;
using System.Linq;

namespace TicketDesk.Web.Client.Models
{
    public class TagMultiSelectModel
    {
        public string InputName { get; set; }
        public string ValueString { get; set; }
        public IEnumerable<string> AvailableOptions { get; set; }
        public string Placeholder { get; set; }
        public bool AllowCustomTags { get; set; }

        public TagMultiSelectModel()
        {
            InputName = "tags";
            ValueString = "";
            AvailableOptions = new List<string>();
            Placeholder = "Type or select options...";
            AllowCustomTags = true;
        }

        public List<string> GetSelectedTags()
        {
            if (string.IsNullOrWhiteSpace(ValueString))
            {
                return new List<string>();
            }
            return ValueString.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                              .Select(t => t.Trim())
                              .Where(t => t.Length > 0)
                              .Distinct(StringComparer.OrdinalIgnoreCase)
                              .ToList();
        }
    }
}
