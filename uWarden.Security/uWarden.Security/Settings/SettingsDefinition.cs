using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Http;
using uWarden.Security.Configuration;
using uWarden.Security.Headers;
using uWarden.Security.Rules;

namespace uWarden.Security.Settings
{
    internal static class SettingsDefinition
    {
        public const long MinRequestBodySize = 1024 * 1024;

        private static readonly string[] ReferrerPolicies =
        [
            "no-referrer", "no-referrer-when-downgrade", "origin", "origin-when-cross-origin",
            "same-origin", "strict-origin", "strict-origin-when-cross-origin", "unsafe-url",
        ];

        private static readonly string[] NotManaged =
            [.. SecuritySnapshotFactory.ConfigurationOnly, nameof(SecurityMiddlewareOptions.CustomHeaders)];

        public static void Normalize(SecurityMiddlewareOptions values)
        {
            values.XFrameOptions = (values.XFrameOptions ?? string.Empty).Trim().ToUpperInvariant();
            values.ReferrerPolicy = (values.ReferrerPolicy ?? string.Empty).Trim();
            values.PermissionsPolicy = SingleLine(values.PermissionsPolicy);
            values.ContentSecurityPolicy = SingleLine(values.ContentSecurityPolicy);
            values.RemoveHeaders = Clean(values.RemoveHeaders);
            values.AllowedIps = Clean(values.AllowedIps);
            values.BlockedIps = Clean(values.BlockedIps);
            values.BlockedPaths = Clean(values.BlockedPaths);
            values.AllowedMethods = Clean(values.AllowedMethods?.Select(x => x?.ToUpperInvariant()));
            values.BlockedQueryPatterns = Clean(values.BlockedQueryPatterns);
        }

        public static JsonObject GetChanges(SecurityMiddlewareOptions original, SecurityMiddlewareOptions values)
        {
            var before = JsonSerializer.SerializeToNode(original)!.AsObject();
            var changes = new JsonObject();

            foreach (var (name, value) in JsonSerializer.SerializeToNode(values)!.AsObject())
            {
                if (!NotManaged.Contains(name) && !JsonNode.DeepEquals(before[name], value))
                    changes[name] = value?.DeepClone();
            }

            return changes;
        }

        public static RuleError? Validate(SecurityMiddlewareOptions values, JsonObject changes)
        {
            bool Changed(params string[] names) => names.Any(changes.ContainsKey);

            if (Changed(nameof(values.HstsMaxAge)) && values.HstsMaxAge < 0)
                return new("InvalidHstsMaxAge", "The duration cannot be negative.", "hstsMaxAge");

            if (Changed(nameof(values.XFrameOptions)) && values.XFrameOptions is not ("DENY" or "SAMEORIGIN"))
                return new("InvalidHeaderValue", "Use DENY or SAMEORIGIN.", "xFrameOptions");

            if (Changed(nameof(values.ReferrerPolicy)) && !ReferrerPolicies.Contains(values.ReferrerPolicy))
                return new("InvalidHeaderValue", "This referrer policy does not exist.", "referrerPolicy");

            if (Changed(nameof(values.PermissionsPolicy), nameof(values.PermissionsPolicyEnabled))
                && (!HeaderSyntax.IsValue(values.PermissionsPolicy) || (values.PermissionsPolicyEnabled && values.PermissionsPolicy.Length == 0)))
                return new("InvalidHeaderValue", "The value is required and can only have ASCII characters, up to 4096.", "permissionsPolicy");

            if (Changed(nameof(values.ContentSecurityPolicy), nameof(values.CspEnabled))
                && (!HeaderSyntax.IsValue(values.ContentSecurityPolicy) || (values.CspEnabled && values.ContentSecurityPolicy.Length == 0)))
                return new("InvalidHeaderValue", "The value is required and can only have ASCII characters, up to 4096.", "contentSecurityPolicy");

            if (Changed(nameof(values.RemoveHeaders)) && !values.RemoveHeaders.All(HeaderSyntax.IsName))
                return new("InvalidHeaderNames", "One of the header names is not valid.", "removeHeaders");

            if (Changed(nameof(values.RemoveHeaders)) && values.RemoveHeaders.Any(HeaderRuleDefinition.IsNeededByBackOffice))
                return new("ReservedHeader", "The server or the backoffice need one of these headers.", "removeHeaders");

            if (Changed(nameof(values.AllowedIps)) && !values.AllowedIps.All(x => IpRule.TryParse(x, out _)))
                return new("InvalidIps", "Use addresses such as 10.0.0.1 or ranges such as 10.0.0.0/8.", "allowedIps");

            if (Changed(nameof(values.BlockedIps)) && !values.BlockedIps.All(x => IpRule.TryParse(x, out _)))
                return new("InvalidIps", "Use addresses such as 10.0.0.1 or ranges such as 10.0.0.0/8.", "blockedIps");

            if (Changed(nameof(values.BlockedPaths)))
            {
                foreach (var value in values.BlockedPaths)
                {
                    if (!value.StartsWith('/') || value.Trim('/').Length == 0 || value.IndexOfAny(['*', '?', '#']) >= 0)
                        return new("InvalidBlockedPath", "Use paths that start with /, without wildcards.", "blockedPaths");

                    if (BackOfficePaths.Contains(new PathString(RequestPath.Normalize(Uri.UnescapeDataString(value)))))
                        return new("ProtectedPath", "The backoffice cannot be blocked.", "blockedPaths");
                }
            }

            if (Changed(nameof(values.AllowedMethods))
                && values.AllowedMethods.Any(x => !SecurityMiddlewareOptions.DefaultAllowedMethods.Contains(x)))
                return new("InvalidMethods", "One of the HTTP methods is not supported.", "allowedMethods");

            if (Changed(nameof(values.MaxRequestBodySizeBytes)) && values.MaxRequestBodySizeBytes < MinRequestBodySize)
                return new("InvalidBodySize", "The limit cannot be lower than 1 MB.", "maxRequestBodySizeBytes");

            return null;
        }

        public static RuleError? ValidateAccess(SecuritySnapshot snapshot, SettingsCaller caller, JsonObject changes)
        {
            if (changes.ContainsKey(nameof(SecurityMiddlewareOptions.EnforceHttps)) && snapshot.Options.EnforceHttps && !caller.IsHttps)
                return new("HttpsRequired", "Open the backoffice over HTTPS to turn this on. If you already do, the proxy is not forwarding the scheme.", "enforceHttps");

            return snapshot.Options.IpRestrictionsEnabled && !snapshot.IsIpAllowed(caller.IpAddress)
                ? new("WouldLockYouOut", $"Your address, {caller.IpAddress}, would lose access to the site.", "allowedIps")
                : null;
        }

        private static List<string> Clean(IEnumerable<string?>? values)
            => (values ?? [])
                .Select(x => (x ?? string.Empty).Trim())
                .Where(x => x.Length > 0)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

        private static string SingleLine(string? value)
            => string.Join(' ', (value ?? string.Empty).Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
    }
}
