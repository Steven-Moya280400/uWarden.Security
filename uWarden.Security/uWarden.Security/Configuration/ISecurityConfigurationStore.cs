namespace uWarden.Security.Configuration
{
    public interface ISecurityConfigurationStore
    {
        bool IsAvailable { get; }

        Task<StoredConfiguration> LoadAsync();
    }
}
