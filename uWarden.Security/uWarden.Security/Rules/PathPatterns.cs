using Microsoft.AspNetCore.Http;
using uCommons.Core.Rules;
using uWarden.Security.Configuration;

namespace uWarden.Security.Rules
{
    internal static class PathPatterns
    {
        public static string Normalize(string? pattern)
        {
            pattern = (pattern ?? string.Empty).Trim();

            return pattern.Contains('%') ? Uri.UnescapeDataString(pattern) : pattern;
        }

        public static RuleError? Validate(string? pattern)
        {
            if (string.IsNullOrEmpty(pattern))
                return null;

            if (!WildcardPattern.IsValid(pattern)
                || !(pattern.StartsWith('/') || pattern.StartsWith('*'))
                || pattern.IndexOfAny(['?', '#']) >= 0)
                return new RuleError("InvalidPattern", "The path must start with / or *, without domain or query string, and have up to 20 wildcards.", "pathPattern");

            var literalStart = pattern.Split('*')[0];

            return literalStart.StartsWith('/') && BackOfficePaths.Contains(new PathString(literalStart))
                ? new RuleError("ProtectedPath", "The backoffice cannot have rules.", "pathPattern")
                : null;
        }

        public static WildcardPattern? Compile(string? pattern)
            => string.IsNullOrWhiteSpace(pattern) ? null : WildcardPattern.ForPath(RequestPath.Normalize(pattern.Trim()));
    }
}
