using System.ComponentModel.DataAnnotations.Schema;

namespace TicketDesk.Domain.Model
{
    [Table("Mst_Header")]
    public class Mst_Header
    {
        public int Id { get; set; }

        public string HeaderName { get; set; }
    }
}