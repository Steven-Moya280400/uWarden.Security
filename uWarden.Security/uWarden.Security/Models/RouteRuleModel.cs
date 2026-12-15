using NPoco;
using Umbraco.Cms.Infrastructure.Persistence.DatabaseAnnotations;
using uWarden.Security.Models.Entities;

namespace uWarden.Security.Models
{
    [TableName(TABLENAME)]
    [PrimaryKey("Id", AutoIncrement = false)]
    [ExplicitColumns]
    public class RouteRuleModel : SecurityUpdatedEntity
    {
        public const string TABLENAME = "uWardenSecurityRouteRule";

        [PrimaryKeyColumn(Name = $"PK_{TABLENAME}", AutoIncrement = false)]
        public new Guid Id
        {
            get => base.Id;
            set => base.Id = value;
        }

        [Column("SortOrder")]
        public int SortOrder { get; set; }

        [Column("Name")]
        [Length(200)]
        public string Name { get; set; } = string.Empty;

        [Column("Enabled")]
        public bool Enabled { get; set; }

        [Column("Pattern")]
        [Length(500)]
        public string Pattern { get; set; } = string.Empty;

        [Column("Methods")]
        [SpecialDbType(SpecialDbTypes.NVARCHARMAX)]
        [NullSetting(NullSetting = NullSettings.Null)]
        public string? Methods { get; set; }

        [Column("Version")]
        public int Version { get; set; }
    }
}
