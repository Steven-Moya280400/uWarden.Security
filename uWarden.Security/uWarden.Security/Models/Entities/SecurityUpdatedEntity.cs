using NPoco;

namespace uWarden.Security.Models.Entities
{
    public abstract class SecurityUpdatedEntity : SecurityEntity
    {
        [Column("UpdatedUtc")]
        public DateTime UpdatedUtc { get; set; }

        [Column("UpdatedByKey")]
        public Guid UpdatedByKey { get; set; }
    }
}
