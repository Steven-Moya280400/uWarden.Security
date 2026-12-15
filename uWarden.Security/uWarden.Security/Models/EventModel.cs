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
    public class EventModel : SecurityEntity
    {
        public const string TABLENAME = "uWardenSecurityEvent";

        [PrimaryKeyColumn(Name = $"PK_{TABLENAME}", AutoIncrement = false)]
        public new Guid Id
        {
            get => base.Id;
            set => base.Id = value;
        }

        [Column("TimestampUtc")]
        public DateTime TimestampUtc { get; set; }

        [Column("ModuleAlias")]
        public string ModuleAlias { get; set; } = string.Empty;

        [Column("RuleId")]
        [NullSetting(NullSetting = NullSettings.Null)]
        public Guid? RuleId { get; set; }

        [Column("Method")]
        public string Method { get; set; } = string.Empty;

        [Column("Path")]
        public string Path { get; set; } = string.Empty;

        [Column("IpTruncated")]
        public string IpTruncated { get; set; } = string.Empty;

        [Column("StatusCode")]
        public int StatusCode { get; set; }
    }
}
