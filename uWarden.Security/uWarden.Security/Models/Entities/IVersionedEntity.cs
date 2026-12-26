namespace uWarden.Security.Models.Entities
{
    public interface IVersionedEntity
    {
        int Version { get; set; }
    }

    public interface ISortedEntity
    {
        int SortOrder { get; set; }
    }
}
