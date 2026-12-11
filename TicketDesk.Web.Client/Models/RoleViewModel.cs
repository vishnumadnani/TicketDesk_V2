namespace TicketDesk.Web.Client.Models
{
    public class RoleViewModel
    {
        public string Id { get; set; }

        public string Name { get; set; }

        public string DisplayName { get; set; }

        public string Description { get; set; }

        public string Discriminator { get; set; }
        public bool IsDefault { get; set; }
    }
}