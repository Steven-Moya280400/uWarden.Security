using NPoco;
using Umbraco.Cms.Infrastructure.Persistence.DatabaseAnnotations;
using uWarden.Security.Models.Entities;

namespace uWarden.Security.Models
{
    public static class CacheRuleModes
    {
        public const string Public = "Public";

        public const string Private = "Private";

        public const string NoCache = "NoCache";

        public const string NoStore = "NoStore";
    }

    [TableName(TABLENAME)]
    [PrimaryKey("Id", AutoIncrement = false)]
    [ExplicitColumns]
    public class CacheRuleModel : SecurityUpdatedEntity, IVersionedEntity, ISortedEntity
    {
        public const string TABLENAME = "uWardenSecurityCacheRule";

        [Column("SortOrder")]
        public int SortOrder { get; set; }

        [Column("Name")]
        [Length(200)]
        public string Name { get; set; } = string.Empty;

        [Column("PathPattern")]
        [Length(500)]
        public string PathPattern { get; set; } = string.Empty;

        [Column("ContentTypePattern")]
        public string ContentTypePattern { get; set; } = string.Empty;

        [Column("Mode")]
        [Length(20)]
        public string Mode { get; set; } = CacheRuleModes.Public;

        [Column("MaxAgeSeconds")]
        [NullSetting(NullSetting = NullSettings.Null)]
        public int? MaxAgeSeconds { get; set; }

        [Column("Immutable")]
        public bool Immutable { get; set; }

        [Column("Enabled")]
        public bool Enabled { get; set; }

        [Column("Version")]
        public int Version { get; set; }
    }
}
