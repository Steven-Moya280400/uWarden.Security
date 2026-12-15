using NPoco;

namespace uWarden.Security.Models.Entities
{
    public abstract class SecurityEntity
    {
        [Column("Id")]
        public Guid Id { get; set; }
    }
}
