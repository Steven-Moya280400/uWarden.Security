using NPoco;
using Umbraco.Cms.Infrastructure.Persistence.DatabaseAnnotations;
using uWarden.Security.Models.Entities;

namespace uWarden.Security.Models
{
    [TableName(TABLENAME)]
    [PrimaryKey("Id", AutoIncrement = false)]
    [ExplicitColumns]
    public class CspReportModel : SecurityEntity
    {
        public const string TABLENAME = "uWardenSecurityCspReport";

        [Column("Fingerprint")]
        [SpecialDbType(SpecialDbTypes.NCHAR)]
        [Length(64)]
        [Index(IndexTypes.UniqueNonClustered, Name = $"IX_{TABLENAME}_Fingerprint")]
        public string Fingerprint { get; set; } = string.Empty;

        [Column("Directive")]
        public string Directive { get; set; } = string.Empty;

        [Column("BlockedUri")]
        [Length(2000)]
        public string BlockedUri { get; set; } = string.Empty;

        [Column("DocumentUri")]
        [Length(2000)]
        public string DocumentUri { get; set; } = string.Empty;

        [Column("Count")]
        public int Count { get; set; } = 0;

        [Column("FirstSeenUtc")]
        public DateTime FirstSeenUtc { get; set; }

        [Column("LastSeenUtc")]
        public DateTime LastSeenUtc { get; set; }
    }
}
