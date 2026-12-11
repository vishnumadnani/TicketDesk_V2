using Postal;
using TicketDesk.Domain.Model;

namespace TicketDesk.Web.Client.Models
{
    public class TicketEmail : Email
    {
        public Ticket Ticket { get; set; }

        public string SiteRootUrl { get; set; }

        public bool IsMultiProject { get; set; }

        public bool ForNewTicket { get; set; }
    }
}