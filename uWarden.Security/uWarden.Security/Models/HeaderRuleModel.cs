using NPoco;
using Umbraco.Cms.Infrastructure.Persistence.DatabaseAnnotations;
using uWarden.Security.Models.Entities;

namespace uWarden.Security.Models
{
    public static class HeaderRuleModes
    {
        public const string Set = "Set";
        public const string Append = "Append";
        public const string Remove = "Remove";
    }

    [TableName(TABLENAME)]
    [PrimaryKey("Id", AutoIncrement = false)]
    [ExplicitColumns]
    public class HeaderRuleModel : SecurityUpdatedEntity, IVersionedEntity, ISortedEntity
    {
        public const string TABLENAME = "uWardenSecurityHeaderRule";

        [Column("SortOrder")]
        public int SortOrder { get; set; }

        [Column("HeaderName")]
        public string HeaderName { get; set; } = string.Empty;

        [Column("Value")]
        [SpecialDbType(SpecialDbTypes.NVARCHARMAX)]
        public string Value { get; set; } = string.Empty;

        [Column("Mode")]
        [Length(20)]
        public string Mode { get; set; } = HeaderRuleModes.Set;

        [Column("PathPattern")]
        [Length(500)]
        public string PathPattern { get; set; } = string.Empty;

        [Column("ContentTypePattern")]
        public string ContentTypePattern { get; set; } = string.Empty;

        [Column("Enabled")]
        public bool Enabled { get; set; }

        [Column("Version")]
        public int Version { get; set; }
    }
}
