using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using uWarden.Security.Caching;
using uWarden.Security.Cookies;
using uWarden.Security.Cors;
using uWarden.Security.Headers;
using uWarden.Security.Models;
using uWarden.Security.Models.Entities;
using uWarden.Security.Routing;
using uWarden.Security.Rules;

namespace uWarden.Security.Configuration
{
    internal sealed class SecuritySnapshotFactory
    {
        private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

        internal static readonly string[] ConfigurationOnly =
        [
            nameof(SecurityMiddlewareOptions.Enabled),
            nameof(SecurityMiddlewareOptions.SafeMode),
            nameof(SecurityMiddlewareOptions.CspIncludesBackOffice),
        ];

        private static readonly HeaderRuleDefinition HeaderDefinition = new();
        private static readonly CacheRuleDefinition CacheDefinition = new();
        private static readonly CorsPolicyDefinition CorsDefinition = new();
        private static readonly CookieRuleDefinition CookieDefinition = new();

        private readonly ILogger<SecuritySnapshotFactory> _logger;

        public SecuritySnapshotFactory(ILogger<SecuritySnapshotFactory> logger) => _logger = logger;

        public SecuritySnapshot Create(SecurityMiddlewareOptions configured, StoredConfiguration stored)
        {
            var options = MergeSettings(configured, stored.Settings);

            return new SecuritySnapshot
            {
                Options = options,
                AllowedIps = ParseIps(options.AllowedIps),
                BlockedIps = ParseIps(options.BlockedIps),
                BlockedPaths = ParsePaths(options.BlockedPaths),
                AllowedMethods = options.AllowedMethods.Count > 0
                    ? options.AllowedMethods
                    : SecurityMiddlewareOptions.DefaultAllowedMethods,
                Headers = BuildHeaders(options, stored.HeaderRules),
                RouteRules = BuildRouteRules(stored.RouteRules),
                CacheRules = Compile<CacheRuleModel, CacheRule>(
                    CacheDefinition.Sort(stored.CacheRules.Where(x => x.Enabled)), CacheRule.TryCreate),
                CorsRules = Compile<CorsPolicyModel, CorsRule>(
                    CorsDefinition.Sort(stored.CorsPolicies.Where(x => x.Enabled)), CorsRule.TryCreate),
                CookieRules = Compile<CookieRuleModel, CookieRule>(
                    CookieDefinition.Sort(stored.CookieRules.Where(x => x.Enabled)), CookieRule.TryCreate),
            };
        }

        internal SecurityMiddlewareOptions MergeSettings(
            SecurityMiddlewareOptions options,
            IEnumerable<SettingsModel> settings)
        {
            foreach (var row in settings.OrderBy(x => x.ModuleAlias, StringComparer.Ordinal))
            {
                if (string.IsNullOrWhiteSpace(row.Json))
                    continue;

                try
                {
                    var merged = JsonSerializer.SerializeToNode(options)!.AsObject();
                    var names = merged.Select(x => x.Key).ToDictionary(x => x, StringComparer.OrdinalIgnoreCase);

                    foreach (var (key, value) in JsonNode.Parse(row.Json)!.AsObject())
                    {
                        if (!names.TryGetValue(key, out var name) || ConfigurationOnly.Contains(name))
                            continue;

                        if (value is null && name != nameof(SecurityMiddlewareOptions.MaxRequestBodySizeBytes))
                            continue;

                        merged[name] = value?.DeepClone();
                    }

                    options = merged.Deserialize<SecurityMiddlewareOptions>(JsonOptions)!;
                }
                catch (Exception ex) when (ex is JsonException or InvalidOperationException or ArgumentException or NullReferenceException)
                {
                    _logger.LogError(ex, "The stored settings of module {ModuleAlias} are not valid and were ignored.", row.ModuleAlias);
                }
            }

            return options;
        }

        private List<IpRule> ParseIps(IEnumerable<string> values)
        {
            var rules = new List<IpRule>();

            foreach (var value in values)
            {
                if (IpRule.TryParse(value, out var rule))
                    rules.Add(rule!);
                else
                    _logger.LogWarning("Ignored invalid IP address or range {Value}.", value);
            }

            return rules;
        }

        private List<PathString> ParsePaths(IEnumerable<string> values)
        {
            var paths = new List<PathString>();

            foreach (var value in values)
            {
                var path = RequestPath.Normalize("/" + Uri.UnescapeDataString((value ?? string.Empty).Trim())).TrimEnd('/');

                if (path.Length == 0)
                    _logger.LogWarning("Ignored invalid blocked path {Value}.", value);
                else
                    paths.Add(new PathString(path));
            }

            return paths;
        }

        private List<HeaderOperation> BuildHeaders(
            SecurityMiddlewareOptions options,
            IEnumerable<HeaderRuleModel> rules)
        {
            var headers = new List<HeaderOperation>();

            foreach (var name in options.RemoveHeaders)
                Add(new HeaderOperation(HeaderMode.Remove, name));

            if (options.XContentTypeOptionsEnabled)
                Add(new HeaderOperation(HeaderMode.Set, "X-Content-Type-Options", "nosniff"));

            if (options.XFrameOptionsEnabled)
                Add(new HeaderOperation(HeaderMode.Set, "X-Frame-Options", options.XFrameOptions));

            if (options.ReferrerPolicyEnabled)
                Add(new HeaderOperation(HeaderMode.Set, "Referrer-Policy", options.ReferrerPolicy));

            if (options.PermissionsPolicyEnabled)
                Add(new HeaderOperation(HeaderMode.Set, "Permissions-Policy", options.PermissionsPolicy));

            if (options.HstsEnabled)
            {
                var hsts = $"max-age={options.HstsMaxAge}" + (options.IncludeSubDomains ? "; includeSubDomains" : "");
                Add(new HeaderOperation(HeaderMode.Set, "Strict-Transport-Security", hsts, HttpsOnly: true));
            }

            if (options.CspEnabled && !string.IsNullOrWhiteSpace(options.ContentSecurityPolicy))
            {
                var name = options.CspReportOnly ? "Content-Security-Policy-Report-Only" : "Content-Security-Policy";
                Add(new HeaderOperation(HeaderMode.Set, name, options.ContentSecurityPolicy, SkipBackOffice: !options.CspIncludesBackOffice));
            }

            foreach (var (name, value) in options.CustomHeaders)
                Add(new HeaderOperation(HeaderMode.Set, name, value));

            foreach (var rule in HeaderDefinition.Sort(rules.Where(x => x.Enabled)))
            {
                if (!Enum.TryParse<HeaderMode>(rule.Mode, ignoreCase: true, out var mode) || !Enum.IsDefined(mode))
                {
                    _logger.LogWarning("Ignored header rule {RuleId}: unknown mode {Mode}.", rule.Id, rule.Mode);
                    continue;
                }

                if (!WildcardPattern.IsValid(rule.PathPattern) || !WildcardPattern.IsValid(rule.ContentTypePattern))
                {
                    _logger.LogWarning("Ignored header rule {RuleId}: its path or content type is too complex.", rule.Id);
                    continue;
                }

                Add(new HeaderOperation(
                    mode,
                    rule.HeaderName,
                    rule.Value,
                    PathPatterns.Compile(rule.PathPattern),
                    WildcardPattern.Optional(rule.ContentTypePattern),
                    SkipBackOffice: true));
            }

            return headers;

            void Add(HeaderOperation header)
            {
                if (!HeaderSyntax.IsName(header.Name) || !HeaderSyntax.IsValue(header.Value))
                {
                    _logger.LogWarning("Ignored header {HeaderName}: its name or value has characters that are not allowed.", header.Name);
                    return;
                }

                headers.Add(header);
            }
        }

        private delegate RuleError? RuleCompiler<TModel, TRule>(TModel model, out TRule? rule);

        private List<TRule> Compile<TModel, TRule>(IEnumerable<TModel> models, RuleCompiler<TModel, TRule> tryCreate)
            where TModel : SecurityEntity
            where TRule : class
        {
            var rules = new List<TRule>();

            foreach (var model in models)
            {
                if (tryCreate(model, out var rule) is { } error)
                    _logger.LogWarning("Ignored {RuleType} {RuleId}: {Error}.", typeof(TRule).Name, model.Id, error.Code);
                else
                    rules.Add(rule!);
            }

            return rules;
        }

        private RouteRuleSet BuildRouteRules(IEnumerable<RouteRuleModel> rules)
        {
            var active = new List<RouteRule>();

            foreach (var rule in RouteRuleOrder.Sort(rules.Where(x => x.Enabled)))
            {
                var status = RouteRule.TryCreate(rule, out var routeRule);

                if (status == RouteRuleOperationStatus.Success)
                    active.Add(routeRule!);
                else
                    _logger.LogWarning("Ignored route rule {RuleId}: {Status}.", rule.Id, status);
            }

            return new RouteRuleSet(active);
        }
    }
}
