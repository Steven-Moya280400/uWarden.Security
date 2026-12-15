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
    public class CspReportModel : SecurityEntity
    {
        public const string TABLENAME = "uWardenSecurityCspReport";

        [PrimaryKeyColumn(Name = $"PK_{TABLENAME}", AutoIncrement = false)]
        public new Guid Id
        {
            get => base.Id;
            set => base.Id = value;
        }

        [Column("Fingerprint")]
        [SpecialDbType(SpecialDbTypes.NCHAR)]
        [Length(64)]
        public string Fingerprint { get; set; }

        [Column("Directive")]
        public string Directive { get; set; } = string.Empty;

        [Column("BlockedUri")]
        public string BlockedUri { get; set; } = string.Empty;

        [Column("DocumentUri")]
        public string DocumentUri { get; set; } = string.Empty;

        [Column("Count")]
        public int Count { get; set; } = 0;

        [Column("FirstSeenUtc")]
        public DateTime FirstSeenUtc { get; set; }

        [Column("LastSeenUtc")]
        public DateTime LastSeenUtc { get; set; }
    }
}
