using uWarden.Security.Models;

namespace uWarden.Security.Configuration
{
    public sealed record StoredConfiguration(
        IReadOnlyCollection<SettingsModel> Settings,
        IReadOnlyCollection<HeaderRuleModel> HeaderRules,
        IReadOnlyCollection<RouteRuleModel> RouteRules)
    {
        public IReadOnlyCollection<CacheRuleModel> CacheRules { get; init; } = [];

        public IReadOnlyCollection<CorsPolicyModel> CorsPolicies { get; init; } = [];

        public IReadOnlyCollection<CookieRuleModel> CookieRules { get; init; } = [];

        public static StoredConfiguration Empty { get; } = new([], [], []);
    }
}
