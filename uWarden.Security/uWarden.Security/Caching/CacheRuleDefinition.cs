using uCommons.Core.Extensions;
using uCommons.Core.Rules;
using uWarden.Security.Headers;
using uWarden.Security.Models;
using uWarden.Security.Rules;

namespace uWarden.Security.Caching
{
    internal sealed class CacheRuleDefinition(SecurityExtension extension) : IRuleDefinition<CacheRuleModel>
    {
        public ExtensionDefinition Extension => extension;

        public string ModuleAlias => "Cache";

        public string TableName => CacheRuleModel.TABLENAME;

        public IEnumerable<CacheRuleModel> Sort(IEnumerable<CacheRuleModel> rules) => RuleOrder.Sort(rules);

        public void Normalize(CacheRuleModel rule)
        {
            rule.Name = (rule.Name ?? string.Empty).Trim();
            rule.PathPattern = PathPatterns.Normalize(rule.PathPattern);
            rule.ContentTypePattern = (rule.ContentTypePattern ?? string.Empty).Trim();

            if (rule.Mode is not (CacheRuleModes.Public or CacheRuleModes.Private))
            {
                rule.MaxAgeSeconds = null;
                rule.Immutable = false;
            }
        }

        public RuleError? Validate(CacheRuleModel rule)
            => rule.Name.Length is 0 or > 200
                ? new RuleError("InvalidName", "The name is required and cannot exceed 200 characters.", "name")
                : CacheRule.TryCreate(rule, out _);
    }
}
