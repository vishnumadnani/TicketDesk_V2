using System.ComponentModel.DataAnnotations.Schema;

namespace TicketDesk.Domain
{
    [Table("Mst_Module")]
    public class Mst_Module
    {
        public int ID { get; set; }
        public int? HeadGroup { get; set; }  
        public int? ProjectID { get; set; }
        public int? DisplayOrder { get; set; }
        public string Name { get; set; }
        
        [NotMapped]
        public string HeaderName { get; set; }
        
        [NotMapped]
        public string ProjectName { get; set; }  
    }
}