using uWarden.Security.Models;
using uWarden.Security.Rules;

namespace uWarden.Security.Cookies
{
    internal sealed class CookieRuleDefinition : IRuleDefinition<CookieRuleModel>
    {
        public string ModuleAlias => "Cookies";

        public string TableName => CookieRuleModel.TABLENAME;

        public IEnumerable<CookieRuleModel> Sort(IEnumerable<CookieRuleModel> rules)
            => rules.OrderBy(x => x.SortOrder).ThenBy(x => x.Id);

        public void Normalize(CookieRuleModel rule)
        {
            rule.NamePattern = (rule.NamePattern ?? string.Empty).Trim();
            rule.SameSite = (rule.SameSite ?? string.Empty).Trim();
        }

        public RuleError? Validate(CookieRuleModel rule) => CookieRule.TryCreate(rule, out _);
    }
}
