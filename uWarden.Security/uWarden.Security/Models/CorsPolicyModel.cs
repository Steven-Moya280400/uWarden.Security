using NPoco;
using Umbraco.Cms.Infrastructure.Persistence.DatabaseAnnotations;
using uWarden.Security.Models.Entities;

namespace uWarden.Security.Models
{
    [TableName(TABLENAME)]
    [PrimaryKey("Id", AutoIncrement = false)]
    [ExplicitColumns]
    public class CorsPolicyModel : SecurityUpdatedEntity, IVersionedEntity
    {
        public const string TABLENAME = "uWardenSecurityCorsPolicy";

        [Column("Name")]
        public string Name { get; set; } = string.Empty;

        [Column("IsDefault")]
        public bool IsDefault { get; set; }

        [Column("PathPattern")]
        [Length(500)]
        [NullSetting(NullSetting = NullSettings.Null)]
        public string? PathPattern { get; set; }

        [Column("Origins")]
        [SpecialDbType(SpecialDbTypes.NVARCHARMAX)]
        public string Origins { get; set; } = string.Empty;

        [Column("Methods")]
        [SpecialDbType(SpecialDbTypes.NVARCHARMAX)]
        [NullSetting(NullSetting = NullSettings.Null)]
        public string? Methods { get; set; }

        [Column("Headers")]
        [SpecialDbType(SpecialDbTypes.NVARCHARMAX)]
        [NullSetting(NullSetting = NullSettings.Null)]
        public string? Headers { get; set; }

        [Column("ExposedHeaders")]
        [SpecialDbType(SpecialDbTypes.NVARCHARMAX)]
        [NullSetting(NullSetting = NullSettings.Null)]
        public string? ExposedHeaders { get; set; }

        [Column("AllowCredentials")]
        public bool AllowCredentials { get; set; }

        [Column("MaxAgeSeconds")]
        [NullSetting(NullSetting = NullSettings.Null)]
        public int? MaxAgeSeconds { get; set; }

        [Column("Enabled")]
        public bool Enabled { get; set; }

        [Column("Version")]
        public int Version { get; set; }
    }
}
