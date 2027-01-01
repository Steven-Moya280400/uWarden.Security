using uCommons.Core.Extensions;
using uCommons.Core.Rules;
using uWarden.Security.Models;
using uWarden.Security.Rules;

namespace uWarden.Security.Cookies
{
    internal sealed class CookieRuleDefinition(SecurityExtension extension) : IRuleDefinition<CookieRuleModel>
    {
        public ExtensionDefinition Extension => extension;

        public string ModuleAlias => "Cookies";

        public string TableName => CookieRuleModel.TABLENAME;

        public IEnumerable<CookieRuleModel> Sort(IEnumerable<CookieRuleModel> rules) => RuleOrder.Sort(rules);

        public void Normalize(CookieRuleModel rule)
        {
            rule.NamePattern = (rule.NamePattern ?? string.Empty).Trim();
            rule.SameSite = (rule.SameSite ?? string.Empty).Trim();
        }

        public RuleError? Validate(CookieRuleModel rule) => CookieRule.TryCreate(rule, out _);
    }
}
