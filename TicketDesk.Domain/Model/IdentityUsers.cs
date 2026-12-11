
using System;
using System.Collections.Generic;
using System.Linq;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Web;

namespace TicketDesk.Domain.Model
{

    [Table("IdentityUsers", Schema = "dbo")]
    public class IdentityUsers
    {

        public string Id { get; set; }
        public string DesignationName { get; set; }

    }

}


