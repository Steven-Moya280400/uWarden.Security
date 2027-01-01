using uCommons.Core.Extensions;
using uCommons.Core.Rules;
using uWarden.Security.Headers;
using uWarden.Security.Models;
using uWarden.Security.Rules;

namespace uWarden.Security.Cors
{
    internal sealed class CorsPolicyDefinition(SecurityExtension extension) : IRuleDefinition<CorsPolicyModel>
    {
        public ExtensionDefinition Extension => extension;

        public string ModuleAlias => "Cors";

        public string TableName => CorsPolicyModel.TABLENAME;

        public IEnumerable<CorsPolicyModel> Sort(IEnumerable<CorsPolicyModel> rules) => MostSpecificFirst(rules);

        public static IEnumerable<CorsPolicyModel> MostSpecificFirst(IEnumerable<CorsPolicyModel> rules)
            => rules
                .OrderByDescending(x => (x.PathPattern ?? string.Empty).Replace("*", string.Empty).Length)
                .ThenBy(x => string.IsNullOrEmpty(x.PathPattern))
                .ThenBy(x => x.Name, StringComparer.OrdinalIgnoreCase)
                .ThenBy(x => x.Id);

        public void Normalize(CorsPolicyModel rule)
        {
            rule.Name = (rule.Name ?? string.Empty).Trim();
            rule.PathPattern = PathPatterns.Normalize(rule.PathPattern);
            rule.IsDefault = rule.PathPattern.Length == 0;

            rule.Origins = HeaderSyntax.JoinList(HeaderSyntax.SplitList(rule.Origins).Select(x => x.TrimEnd('/').ToLowerInvariant())) ?? string.Empty;
            rule.Methods = HeaderSyntax.JoinList(HeaderSyntax.SplitList(rule.Methods).Select(x => x.ToUpperInvariant()));
            rule.Headers = HeaderSyntax.JoinList(HeaderSyntax.SplitList(rule.Headers));
            rule.ExposedHeaders = HeaderSyntax.JoinList(HeaderSyntax.SplitList(rule.ExposedHeaders));
        }

        public RuleError? Validate(CorsPolicyModel rule)
            => rule.Name.Length is 0 or > 200
                ? new RuleError("InvalidName", "The name is required and cannot exceed 200 characters.", "name")
                : CorsRule.TryCreate(rule, out _);
    }
}
