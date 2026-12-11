namespace TicketDesk.Web.Client.Models
{
    public class RoleFeatureViewModel
    {
        public string IdentityFeatureId { get; set; }
        public string FeatureName { get; set; }
        public string ParentFeatureId { get; set; }
        public string Area { get; set; }
        public string ControllerName { get; set; }
        public string ActionName { get; set; }
        public int DisplayOrder { get; set; }
        public string RoleId { get; set; }
        public bool Visible { get; set; }
        public bool CanAdd { get; set; }
        public bool CanEdit { get; set; }
        public bool CanDelete { get; set; }
    }
}