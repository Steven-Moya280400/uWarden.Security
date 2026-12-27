using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Infrastructure.Scoping;
using uWarden.Security.Models;

namespace uWarden.Security.Configuration
{
    internal sealed class DatabaseSecurityConfigurationStore : ISecurityConfigurationStore
    {
        private readonly IScopeProvider _scopeProvider;
        private readonly IRuntimeState _runtimeState;

        public DatabaseSecurityConfigurationStore(IScopeProvider scopeProvider, IRuntimeState runtimeState)
        {
            _scopeProvider = scopeProvider;
            _runtimeState = runtimeState;
        }

        public bool IsAvailable => _runtimeState.Level == RuntimeLevel.Run;

        public async Task<StoredConfiguration> LoadAsync()
        {
            using var scope = _scopeProvider.CreateScope(autoComplete: true);
            var database = scope.Database;

            var settings = await database.FetchAsync<SettingsModel>($"SELECT * FROM {SettingsModel.TABLENAME}");
            var headers = await database.FetchAsync<HeaderRuleModel>($"SELECT * FROM {HeaderRuleModel.TABLENAME}");
            var routes = await database.FetchAsync<RouteRuleModel>($"SELECT * FROM {RouteRuleModel.TABLENAME}");

            var caches = await database.FetchAsync<CacheRuleModel>($"SELECT * FROM {CacheRuleModel.TABLENAME}");
            var cors = await database.FetchAsync<CorsPolicyModel>($"SELECT * FROM {CorsPolicyModel.TABLENAME}");
            var cookies = await database.FetchAsync<CookieRuleModel>($"SELECT * FROM {CookieRuleModel.TABLENAME}");

            return new StoredConfiguration(settings, headers, routes)
            {
                CacheRules = caches,
                CorsPolicies = cors,
                CookieRules = cookies,
            };
        }
    }
}
