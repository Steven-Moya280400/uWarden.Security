using uCommons.Core.Extensions;
using uWarden.Security.Configuration;
using uWarden.Security.Models;

namespace uWarden.Security
{
    internal sealed class SecurityExtension : ExtensionDefinition
    {
        public const string AuditTable = "uWardenSecurityAudit";

        public const int Lock = -829501;

        private readonly SecurityConfigurationProvider _provider;

        public SecurityExtension(SecurityConfigurationProvider provider) => _provider = provider;

        public override string Alias => "uWarden.Security";

        public override int LockId => Lock;

        public override string AuditTableName => AuditTable;

        public override IReadOnlyCollection<string> AuditNameFields { get; } =
            [nameof(RouteRuleModel.Name), nameof(HeaderRuleModel.HeaderName), nameof(CookieRuleModel.NamePattern)];

        public override void OnChanged() => _provider.Invalidate();
    }
}
