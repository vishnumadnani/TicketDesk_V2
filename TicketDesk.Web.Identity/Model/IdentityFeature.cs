using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TicketDesk.Web.Identity.Model
{
    [Table(name: "IdentityFeature")]
    public class IdentityFeature
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public Guid Id { get; set; }

        public string Name { get; set; }

        [ForeignKey("ParentFeature")]
        public Guid? ParentFeatureId { get; set; }

        public virtual IdentityFeature ParentFeature { get; set; }

        public string Area { get; set; }

        public string ControllerName { get; set; }

        public string ActionName { get; set; }

        public bool IsExternal { get; set; }

        public string ExternalUrl { get; set; }

        public int DisplayOrder { get; set; }

        [NotMapped]
        public bool Permitted { get; set; }
        [NotMapped]

        public bool Visible { get; set; }
        [NotMapped]
        public bool Full { get; set; }
        [NotMapped]
        public bool Add { get; set; }
        [NotMapped]
        public bool Edit { get; set; }
        [NotMapped]
        public bool Delete { get; set; }
    }
}
