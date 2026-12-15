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
    public class CookieRuleModel : SecurityUpdatedEntity
    {
        public const string TABLENAME = "uWardenSecurityCookieRule";

        [PrimaryKeyColumn(Name = $"PK_{TABLENAME}", AutoIncrement = false)]
        public new Guid Id
        {
            get => base.Id;
            set => base.Id = value;
        }

        [Column("SortOrder")]
        public int SortOrder { get; set; }

        [Column("Name")]
        public string NamePattern { get; set; } = string.Empty;

        [Column("Secure")]
        public bool Secure { get; set; }

        [Column("HttpOnly")]
        public bool HttpOnly { get; set; }

        [Column("SameSite")]
        [Length(10)]
        public string SameSite { get; set; } = string.Empty;

        [Column("Enabled")]
        public bool Enabled { get; set; }

        [Column("Version")]
        public int Version { get; set; }
    }
}
