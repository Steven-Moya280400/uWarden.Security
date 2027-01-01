using Microsoft.AspNetCore.Cors.Infrastructure;
using uCommons.Core.Rules;
using uWarden.Security.Configuration;
using uWarden.Security.Headers;
using uWarden.Security.Models;
using uWarden.Security.Rules;

namespace uWarden.Security.Cors
{
    internal sealed class CorsRule
    {
        public const string Any = "*";
        public const int MaxAgeLimit = 86400;

        private const string SubdomainWildcard = "://*.";

        private readonly WildcardPattern? _path;

        private CorsRule(WildcardPattern? path, CorsPolicy policy)
        {
            _path = path;
            Policy = policy;
        }

        public CorsPolicy Policy { get; }

        public bool AppliesTo(string path) => _path is null || _path.IsMatch(path);

        public static RuleError? TryCreate(CorsPolicyModel model, out CorsRule? rule)
        {
            rule = null;

            if (PathPatterns.Validate(model.PathPattern) is { } pathError)
                return pathError;

            var builder = new CorsPolicyBuilder();
            var origins = HeaderSyntax.SplitList(model.Origins);

            if (origins.Contains(Any))
            {
                if (model.AllowCredentials)
                    return new RuleError("CredentialsWithAnyOrigin", "Credentials need a list of specific origins.", "allowCredentials");

                builder.AllowAnyOrigin();
            }
            else
            {
                if (origins.Length == 0 || !origins.All(IsOrigin))
                    return new RuleError("InvalidOrigins", "Use origins such as https://example.com or https://*.example.com, without path, or * for any.", "origins");

                builder.WithOrigins(origins).SetIsOriginAllowedToAllowWildcardSubdomains();

                if (model.AllowCredentials)
                    builder.AllowCredentials();
            }

            var methods = HeaderSyntax.SplitList(model.Methods);

            if (methods.Any(x => !SecurityMiddlewareOptions.DefaultAllowedMethods.Contains(x)))
                return new RuleError("InvalidMethods", "One of the HTTP methods is not supported.", "methods");

            _ = methods.Length == 0 ? builder.AllowAnyMethod() : builder.WithMethods(methods);

            var headers = HeaderSyntax.SplitList(model.Headers);

            if (!headers.All(HeaderSyntax.IsName))
                return new RuleError("InvalidHeaderNames", "One of the header names is not valid.", "headers");

            _ = headers.Length == 0 || headers.Contains(Any) ? builder.AllowAnyHeader() : builder.WithHeaders(headers);

            var exposed = HeaderSyntax.SplitList(model.ExposedHeaders);

            if (!exposed.All(HeaderSyntax.IsName) || !HeaderSyntax.IsValue(model.ExposedHeaders ?? string.Empty))
                return new RuleError("InvalidHeaderNames", "One of the header names is not valid.", "exposedHeaders");

            builder.WithExposedHeaders(exposed);

            if (model.MaxAgeSeconds is { } maxAge)
            {
                if (maxAge is < 0 or > MaxAgeLimit)
                    return new RuleError("InvalidCorsMaxAge", "The duration must be between 0 seconds and one day.", "maxAgeSeconds");

                builder.SetPreflightMaxAge(TimeSpan.FromSeconds(maxAge));
            }

            rule = new CorsRule(PathPatterns.Compile(model.PathPattern), builder.Build());
            return null;
        }

        private static bool IsOrigin(string value)
        {
            var isWildcard = value.Contains(SubdomainWildcard);
            var origin = isWildcard ? value.Replace(SubdomainWildcard, "://") : value;

            return !origin.Contains('*')
                && Uri.TryCreate(origin, UriKind.Absolute, out var uri)
                && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)
                && origin.StartsWith(uri.Scheme + "://", StringComparison.OrdinalIgnoreCase)
                && uri.UserInfo.Length == 0
                && origin.IndexOfAny(['/', '?', '#', '\\'], uri.Scheme.Length + 3) < 0
                && (!isWildcard || uri.Host.Contains('.') || uri.IsLoopback);
        }
    }
}
