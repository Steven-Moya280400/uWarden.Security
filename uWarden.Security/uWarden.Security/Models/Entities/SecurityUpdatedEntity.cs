using NPoco;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace uWarden.Security.Models.Entities
{
    public abstract class SecurityUpdatedEntity : SecurityEntity
    {
        [Column("UpdatedUtc")]
        public DateTime UpdatedUtc { get; set; }

        [Column("UpdatedByKey")]
        public Guid UpdatedByKey { get; set; }
    }
}
