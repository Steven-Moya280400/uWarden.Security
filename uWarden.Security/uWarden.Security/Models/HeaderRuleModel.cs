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
    internal class HeaderRuleModel : SecurityUpdatedEntity
    {
        public const string TABLENAME = "uWardenSecurityHeaderRule";

        [PrimaryKeyColumn(Name = $"PK_{TABLENAME}", AutoIncrement = false)]
        public new Guid Id
        {
            get => base.Id;
            set => base.Id = value;
        }

        [Column("SortOrder")]
        public int SortOrder { get; set; }

        [Column("HeaderName")]
        public string HeaderName { get; set; } = string.Empty;

        [Column("Value")]
        public string Value { get; set; } = string.Empty;

        [Column("Mode")]
        public string Mode { get; set; } = string.Empty;

        [Column("PathPattern")]
        public string PathPattern { get; set; } = string.Empty;

        [Column("ContentTypePattern")]
        public string ContentTypePattern { get; set; } = string.Empty;

        [Column("Enabled")]
        public bool Enabled { get; set; }

        [Column("Version")]
        public int Version { get; set; }
    }
}
