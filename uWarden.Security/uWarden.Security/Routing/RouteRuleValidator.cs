using Microsoft.AspNetCore.Http;
using uWarden.Security.Models;
using uWarden.Security.Rules;

namespace uWarden.Security.Routing
{
    internal static class RouteRuleValidator
    {
        private const int MaxRedirects = 10;

        public static RouteRuleOperationStatus Validate(RouteRuleModel rule, IEnumerable<RouteRuleModel> others)
        {
            if (string.IsNullOrWhiteSpace(rule.Name) || rule.Name.Length > 200)
                return RouteRuleOperationStatus.InvalidName;

            if (rule.Pattern.Length > 500)
                return RouteRuleOperationStatus.InvalidPattern;

            if (rule.Target?.Length > 2000)
                return RouteRuleOperationStatus.InvalidTarget;

            var status = RouteRule.TryCreate(rule, out var compiled);

            if (status != RouteRuleOperationStatus.Success)
                return status;

            var literalStart = rule.Pattern.Split('*')[0];

            if (literalStart.StartsWith('/') && RouteRuleSet.IsProtected(new PathString(literalStart)))
                return RouteRuleOperationStatus.ProtectedPath;

            if (rule.StatusCode is not null && rule.StatusCode != compiled!.StatusCode)
                return RouteRuleOperationStatus.InvalidStatusCode;

            if (compiled!.Methods.Any(x => !SecurityMiddlewareOptions.DefaultAllowedMethods.Contains(x)))
                return RouteRuleOperationStatus.InvalidMethods;

            return rule.Enabled && compiled.Target is not null && Loops(compiled, rule, others)
                ? RouteRuleOperationStatus.RedirectLoop
                : RouteRuleOperationStatus.Success;
        }

        private static bool Loops(RouteRule compiled, RouteRuleModel rule, IEnumerable<RouteRuleModel> others)
        {
            var rules = new RouteRuleSet(RuleOrder.Sort(others.Append(rule).Where(x => x.Enabled))
                .Select(x => RouteRule.TryCreate(x, out var other) == RouteRuleOperationStatus.Success ? other : null)
                .OfType<RouteRule>());

            var method = compiled.Methods.FirstOrDefault() ?? HttpMethods.Get;
            var sample = rule.Pattern.Replace("*", "x");
            var path = sample.StartsWith('/') ? sample : "/" + sample;

            for (var i = 0; i < MaxRedirects; i++)
            {
                if (rules.Match(method, new PathString(path)) is not { Rule.Target: { } target } match)
                    return false;

                var location = target.Build(match.Captures, PathString.Empty, QueryString.Empty);

                if (!location.StartsWith('/'))
                    return false;

                var next = Uri.UnescapeDataString(location.Split('?', '#')[0]);

                if (next == path)
                    return false;

                path = next;
            }

            return true;
        }
    }
}
