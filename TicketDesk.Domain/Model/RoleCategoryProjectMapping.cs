using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Web;

namespace TicketDesk.Web.Client.Models
{
    [Table("RoleCategoryProjectMapping")]
    public class RoleCategoryProjectMapping
    {
        [Key]
        public int Id { get; set; }

        public string RoleId { get; set; }

        public string CategoryName { get; set; }

        public string ProjectId { get; set; }      // <-- string

        public string ProjectName { get; set; }    // <-- string

        public string TicketType { get; set; }     // <-- string

        public string Priority { get; set; }       // <-- string
    }
}