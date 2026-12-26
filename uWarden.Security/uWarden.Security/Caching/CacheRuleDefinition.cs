using uWarden.Security.Headers;
using uWarden.Security.Models;
using uWarden.Security.Rules;

namespace uWarden.Security.Caching
{
    internal sealed class CacheRuleDefinition : IRuleDefinition<CacheRuleModel>
    {
        public string ModuleAlias => "Cache";

        public string TableName => CacheRuleModel.TABLENAME;

        public IEnumerable<CacheRuleModel> Sort(IEnumerable<CacheRuleModel> rules)
            => rules.OrderBy(x => x.SortOrder).ThenBy(x => x.Id);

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
