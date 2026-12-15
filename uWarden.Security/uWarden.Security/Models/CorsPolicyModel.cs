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
    public class CorsPolicyModel : SecurityUpdatedEntity
    {
        public const string TABLENAME = "uWardenSecurityCorsPolicy";

        [PrimaryKeyColumn(Name = $"PK_{TABLENAME}", AutoIncrement = false)]
        public new Guid Id
        {
            get => base.Id;
            set => base.Id = value;
        }

        [Column("Name")]
        public string? Name { get; set; }

        [Column("IsDefault")]
        public bool IsDefault { get; set; }

        [Column("Origins")]
        public string? Origins { get; set; }

        [Column("Methods")]
        [SpecialDbType(SpecialDbTypes.NVARCHARMAX)]
        [NullSetting(NullSetting = NullSettings.Null)]
        public string? Methods { get; set; }

        [Column("Headers")]
        [SpecialDbType(SpecialDbTypes.NVARCHARMAX)]
        [NullSetting(NullSetting = NullSettings.Null)]
        public string? Headers { get; set; }

        [Column("AllowCredentials")]
        public bool? AllowCredentials { get; set; }

        [Column("MaxAgeSeconds")]
        public int? MaxAgeSeconds { get; set; }

        [Column("Enabled")]
        public bool Enabled { get; set; }

        [Column("Version")]
        public int Version { get; set; }
    }
}
