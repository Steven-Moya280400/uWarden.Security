using NPoco;
using Umbraco.Cms.Infrastructure.Persistence.DatabaseAnnotations;
using uCommons.Core.Entities;

namespace uWarden.Security.Models
{
    public static class RouteRuleActions
    {
        public const string Block = "Block";
        public const string Redirect = "Redirect";
    }

    [TableName(TABLENAME)]
    [PrimaryKey("Id", AutoIncrement = false)]
    [ExplicitColumns]
    public class RouteRuleModel : UpdatedEntity, IVersionedEntity, ISortedEntity
    {
        public const string TABLENAME = "uWardenSecurityRouteRule";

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

        [Column("Action")]
        [Length(20)]
        public string Action { get; set; } = RouteRuleActions.Block;

        [Column("Target")]
        [Length(2000)]
        [NullSetting(NullSetting = NullSettings.Null)]
        public string? Target { get; set; }

        [Column("StatusCode")]
        [NullSetting(NullSetting = NullSettings.Null)]
        public int? StatusCode { get; set; }

        [Column("Version")]
        public int Version { get; set; }
    }
}
