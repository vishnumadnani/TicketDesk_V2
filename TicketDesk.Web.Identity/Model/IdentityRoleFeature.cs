using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TicketDesk.Web.Identity.Model
{
    public class IdentityRoleFeature
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public Guid Id { get; set; }

        public string RoleId { get; set; }

        [ForeignKey("IdentityFeature")]
        public Guid IdentityFeatureId { get; set; }

        public bool Visible { get; set; }
        public bool Full { get; set; }
        public bool Add { get; set; }
        public bool Edit { get; set; }
        public bool Delete { get; set; }

        public IdentityFeature IdentityFeature { get; set; }

    }
}
