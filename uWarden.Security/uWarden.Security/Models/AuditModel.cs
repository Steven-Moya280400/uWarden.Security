using NPoco;
using Umbraco.Cms.Infrastructure.Persistence.DatabaseAnnotations;
using uWarden.Security.Models.Entities;

namespace uWarden.Security.Models
{
    public static class AuditActions
    {
        public const string Create = "Create";
        public const string Update = "Update";
        public const string Delete = "Delete";
    }

    [TableName(TABLENAME)]
    [PrimaryKey("Id", AutoIncrement = false)]
    [ExplicitColumns]
    public class AuditModel : SecurityEntity
    {
        public const string TABLENAME = "uWardenSecurityAudit";

        [Column("ModuleAlias")]
        [Length(100)]
        public string ModuleAlias { get; set; } = string.Empty;

        [Column("EntityId")]
        [NullSetting(NullSetting = NullSettings.Null)]
        public Guid? EntityId { get; set; }

        [Column("Action")]
        [Length(20)]
        public string Action { get; set; } = string.Empty;

        [Column("ChangedUtc")]
        public DateTime ChangedUtc { get; set; }

        [Column("ChangedByKey")]
        public Guid ChangedByKey { get; set; }

        [Column("OldJson")]
        [SpecialDbType(SpecialDbTypes.NVARCHARMAX)]
        [NullSetting(NullSetting = NullSettings.Null)]
        public string? OldJson { get; set; }

        [Column("NewJson")]
        [SpecialDbType(SpecialDbTypes.NVARCHARMAX)]
        [NullSetting(NullSetting = NullSettings.Null)]
        public string? NewJson { get; set; }
    }
}
