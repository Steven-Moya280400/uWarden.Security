using Microsoft.AspNetCore.Http;
using uWarden.Security.Configuration;
using uWarden.Security.Models;

namespace uWarden.Security.Routing
{
    internal sealed class RouteRule
    {
        private readonly WildcardPattern? _wildcard;

        private RouteRule(string pattern, string[] methods, int statusCode, RedirectTarget? target)
        {
            Pattern = pattern;
            Methods = methods;
            StatusCode = statusCode;
            Target = target;
            _wildcard = pattern.Contains('*') ? WildcardPattern.ForPath(pattern) : null;
        }

        public string Pattern { get; }

        public string[] Methods { get; }

        public int StatusCode { get; }

        public RedirectTarget? Target { get; }

        public bool IsExact => _wildcard is null;

        public static RouteRuleOperationStatus TryCreate(RouteRuleModel model, out RouteRule? rule)
        {
            rule = null;

            var pattern = (model.Pattern ?? string.Empty).Trim();

            if (!(pattern.StartsWith('/') || pattern.StartsWith('*')) || pattern.IndexOfAny(['?', '#']) >= 0 || !WildcardPattern.IsValid(pattern))
                return RouteRuleOperationStatus.InvalidPattern;

            pattern = RequestPath.Normalize(pattern);

            var methods = SplitMethods(model.Methods);

            if (string.Equals(model.Action, RouteRuleActions.Block, StringComparison.OrdinalIgnoreCase))
            {
                var statusCode = model.StatusCode is >= 400 and <= 599
                    ? model.StatusCode.Value
                    : StatusCodes.Status403Forbidden;

                rule = new RouteRule(pattern, methods, statusCode, target: null);
                return RouteRuleOperationStatus.Success;
            }

            if (string.Equals(model.Action, RouteRuleActions.Redirect, StringComparison.OrdinalIgnoreCase))
            {
                if (RedirectTarget.Parse(model.Target, pattern.Count(x => x == '*')) is not { } target)
                    return RouteRuleOperationStatus.InvalidTarget;

                var statusCode = model.StatusCode is 301 or 302 or 307 or 308
                    ? model.StatusCode.Value
                    : StatusCodes.Status301MovedPermanently;

                rule = new RouteRule(pattern, methods, statusCode, target);
                return RouteRuleOperationStatus.Success;
            }

            return RouteRuleOperationStatus.InvalidAction;
        }

        public static string[] SplitMethods(string? methods)
            => (methods ?? string.Empty)
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(x => x.ToUpperInvariant())
                .Distinct()
                .ToArray();

        public bool AppliesTo(string method)
            => Methods.Length == 0 || Methods.Contains(method, StringComparer.OrdinalIgnoreCase);

        public IReadOnlyList<string>? Match(string path) => _wildcard is null ? [] : _wildcard.Match(path);
    }
}
