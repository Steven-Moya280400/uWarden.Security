using NPoco;
using Umbraco.Cms.Infrastructure.Persistence.DatabaseAnnotations;
using uCommons.Core.Entities;

namespace uWarden.Security.Models
{
    [TableName(TABLENAME)]
    [PrimaryKey("Id", AutoIncrement = false)]
    [ExplicitColumns]
    public class SettingsModel : UpdatedEntity, IVersionedEntity
    {
        public const string TABLENAME = "uWardenSecuritySettings";

        [Column("ModuleAlias")]
        [Length(100)]
        [Index(IndexTypes.UniqueNonClustered, Name = $"IX_{TABLENAME}_ModuleAlias")]
        public string ModuleAlias { get; set; } = string.Empty;

        [Column("Json")]
        [SpecialDbType(SpecialDbTypes.NVARCHARMAX)]
        [NullSetting(NullSetting = NullSettings.Null)]
        public string? Json { get; set; }

        [Column("Version")]
        public int Version { get; set; }
    }
}
