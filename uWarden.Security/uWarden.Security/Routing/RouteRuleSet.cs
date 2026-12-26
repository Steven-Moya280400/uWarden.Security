using Microsoft.AspNetCore.Http;
using uWarden.Security.Configuration;

namespace uWarden.Security.Routing
{
    internal readonly record struct RouteRuleMatch(RouteRule Rule, IReadOnlyList<string> Captures);

    internal sealed class RouteRuleSet
    {
        private static readonly PathString[] ProtectedPaths = ["/umbraco", "/App_Plugins"];

        private readonly Dictionary<string, List<(int Order, RouteRule Rule)>> _exact = new(StringComparer.OrdinalIgnoreCase);
        private readonly List<(int Order, RouteRule Rule)> _wildcards = [];

        public RouteRuleSet(IEnumerable<RouteRule> rules)
        {
            var order = 0;

            foreach (var rule in rules)
            {
                if (!rule.IsExact)
                {
                    _wildcards.Add((order++, rule));
                    continue;
                }

                var key = rule.Pattern.TrimEnd('/');

                if (!_exact.TryGetValue(key, out var sameRoute))
                    _exact[key] = sameRoute = [];

                sameRoute.Add((order++, rule));
            }

            Count = order;
            HasBlocks = _wildcards.Concat(_exact.Values.SelectMany(x => x)).Any(x => x.Rule.Target is null);
        }

        public int Count { get; }

        public bool HasBlocks { get; }

        public static bool IsProtected(PathString path)
            => ProtectedPaths.Any(x => path.StartsWithSegments(x, StringComparison.OrdinalIgnoreCase));

        public RouteRuleMatch? Match(string method, PathString requestPath)
        {
            var path = RequestPath.Normalize(requestPath.Value);

            if (Count == 0 || IsProtected(new PathString(path)))
                return null;

            var exactOrder = int.MaxValue;
            RouteRuleMatch? match = null;

            if (_exact.TryGetValue(path.TrimEnd('/'), out var sameRoute))
            {
                foreach (var (order, rule) in sameRoute)
                {
                    if (!rule.AppliesTo(method))
                        continue;

                    exactOrder = order;
                    match = new RouteRuleMatch(rule, []);
                    break;
                }
            }

            foreach (var (order, rule) in _wildcards)
            {
                if (order > exactOrder)
                    break;

                if (rule.AppliesTo(method) && rule.Match(path) is { } captures)
                    return new RouteRuleMatch(rule, captures);
            }

            return match;
        }
    }
}
