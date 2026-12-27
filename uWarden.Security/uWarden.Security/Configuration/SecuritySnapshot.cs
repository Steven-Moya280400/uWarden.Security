using System.Net;
using Microsoft.AspNetCore.Http;
using uWarden.Security.Caching;
using uWarden.Security.Cookies;
using uWarden.Security.Cors;
using uWarden.Security.Headers;
using uWarden.Security.Routing;

namespace uWarden.Security.Configuration
{
    internal sealed class SecuritySnapshot
    {
        public required SecurityMiddlewareOptions Options { get; init; }

        public required IReadOnlyList<IpRule> AllowedIps { get; init; }

        public required IReadOnlyList<IpRule> BlockedIps { get; init; }

        public required IReadOnlyList<PathString> BlockedPaths { get; init; }

        public required IReadOnlyList<string> AllowedMethods { get; init; }

        public required IReadOnlyList<HeaderOperation> Headers { get; init; }

        public required RouteRuleSet RouteRules { get; init; }

        public required IReadOnlyList<CacheRule> CacheRules { get; init; }

        public required IReadOnlyList<CorsRule> CorsRules { get; init; }

        public required IReadOnlyList<CookieRule> CookieRules { get; init; }

        public bool IsIpAllowed(IPAddress? address)
        {
            if (address is null || BlockedIps.Any(rule => rule.Matches(address)))
                return false;

            return Options.AllowedIps.Count == 0 || AllowedIps.Any(rule => rule.Matches(address));
        }
    }

    internal enum HeaderMode
    {
        Set,
        Append,
        Remove,
    }

    internal sealed record HeaderOperation(
        HeaderMode Mode,
        string Name,
        string Value = "",
        WildcardPattern? Path = null,
        WildcardPattern? ContentType = null,
        bool HttpsOnly = false,
        bool SkipBackOffice = false)
    {
        public bool AppliesTo(HttpContext context, string path)
            => (!HttpsOnly || context.Request.IsHttps)
                && !(SkipBackOffice && BackOfficePaths.Contains(path))
                && (Path is null || Path.IsMatch(path))
                && ContentTypes.IsMatch(ContentType, context.Response.ContentType);
    }
}
