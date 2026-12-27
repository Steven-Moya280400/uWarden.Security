using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Sync;

namespace uWarden.Security.Configuration
{
    public sealed class SecurityConfigurationCacheRefresherNotification : CacheRefresherNotification
    {
        public SecurityConfigurationCacheRefresherNotification(object messageObject, MessageType messageType)
            : base(messageObject, messageType)
        { }
    }

    internal sealed class SecurityConfigurationCacheRefresher : CacheRefresherBase<SecurityConfigurationCacheRefresherNotification>
    {
        public static readonly Guid UniqueId = Guid.Parse("5b0f3c52-3a0e-4c53-9f0d-1d6a7a0f2c11");

        private readonly SecurityConfigurationProvider _provider;

        public SecurityConfigurationCacheRefresher(
            AppCaches appCaches,
            IEventAggregator eventAggregator,
            ICacheRefresherNotificationFactory factory,
            SecurityConfigurationProvider provider)
            : base(appCaches, eventAggregator, factory)
            => _provider = provider;

        public override Guid RefresherUniqueId => UniqueId;

        public override string Name => "uWarden.Security configuration";

        public override void RefreshAll()
        {
            _provider.Invalidate();
            base.RefreshAll();
        }
    }
}
