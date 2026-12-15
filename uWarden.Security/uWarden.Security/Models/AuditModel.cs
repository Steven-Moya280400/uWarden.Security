using NPoco;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Umbraco.Cms.Infrastructure.Persistence.DatabaseAnnotations;
using uWarden.Security.Models.Entities;

namespace uWarden.Security.Models
{
    [TableName(TABLENAME)]
    [PrimaryKey("Id", AutoIncrement = false)]
    [ExplicitColumns]
    public class AuditModel : SecurityEntity
    {
        public const string TABLENAME = "uWardenSecurityAudit";

        [PrimaryKeyColumn(Name = $"PK_{TABLENAME}", AutoIncrement = false)]
        public new Guid Id
        {
            get => base.Id;
            set => base.Id = value;
        }

        [Column("ModuleAlias")]
        [Length(100)]
        public string? ModuleAlias { get; set; }

        [Column("EntityId")]
        [NullSetting(NullSetting = NullSettings.Null)]
        public Guid? EntityId { get; set; }

        [Column("Action")]
        [Length(20)]
        public string? Action { get; set; }

        [Column("ChangedUtc")]
        public DateTime ChangedUtc { get; set; }

        [Column("ChangedByKey")]
        public Guid ChangedByKey { get; set; }

        [Column("OldJson")]
        [SpecialDbType(SpecialDbTypes.NVARCHARMAX)]
        public string? OldJson { get; set; }

        [Column("NewJson")]
        [SpecialDbType(SpecialDbTypes.NVARCHARMAX)]
        public string? NewJson { get; set; }
    }
}
