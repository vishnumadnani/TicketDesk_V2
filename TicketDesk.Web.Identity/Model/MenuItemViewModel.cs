using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TicketDesk.Web.Identity.Model
{
    public class MenuItemViewModel
    {
        public string UserName { get; set; }
        public string RoleId { get; set; }
        public string IdentityFeatureId { get; set; }

        public bool? Visible { get; set; } 
        public bool? Add { get; set; }
        public bool? Edit { get; set; }
        public bool? Delete { get; set; }

        public string ControllerName { get; set; }
        public string ActionName { get; set; }
    }
}
