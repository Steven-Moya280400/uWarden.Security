using Umbraco.Cms.Core.Cache;

namespace uWarden.Security.Configuration
{
    public interface ISecurityConfigurationRefresher
    {
        void RefreshAllServers();
    }

    internal sealed class SecurityConfigurationRefresher : ISecurityConfigurationRefresher
    {
        private readonly DistributedCache _distributedCache;

        public SecurityConfigurationRefresher(DistributedCache distributedCache) => _distributedCache = distributedCache;

        public void RefreshAllServers() => _distributedCache.RefreshAll(SecurityConfigurationCacheRefresher.UniqueId);
    }
}
