using NPoco;
using Umbraco.Cms.Infrastructure.Persistence.DatabaseAnnotations;
using uWarden.Security.Models.Entities;

namespace uWarden.Security.Models
{
    [TableName(TABLENAME)]
    [PrimaryKey("Id", AutoIncrement = false)]
    [ExplicitColumns]
    public class SettingsModel : SecurityUpdatedEntity
    {
        public const string TABLENAME = "uWardenSecuritySettings";

        [PrimaryKeyColumn(Name = $"PK_{TABLENAME}", AutoIncrement = false)]
        public new Guid Id
        {
            get => base.Id;
            set => base.Id = value;
        }

        [Column("ModuleAlias")]
        [Length(100)]
        public string? ModuleAlias { get; set; }

        [Column("Json")]
        [SpecialDbType(SpecialDbTypes.NVARCHARMAX)]
        [NullSetting(NullSetting = NullSettings.Null)]
        public string? Json { get; set; }

        [Column("Version")]
        public int Version { get; set; }
    }
}
