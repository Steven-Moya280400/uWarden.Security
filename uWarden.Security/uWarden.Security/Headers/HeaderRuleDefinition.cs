using uCommons.Core.Extensions;
using uCommons.Core.Rules;
using uWarden.Security.Models;
using uWarden.Security.Rules;

namespace uWarden.Security.Headers
{
    internal sealed class HeaderRuleDefinition(SecurityExtension extension) : IRuleDefinition<HeaderRuleModel>
    {
        private static readonly string[] ReservedNames =
        [
            "Connection", "Content-Encoding", "Content-Length", "Keep-Alive", "Set-Cookie", "Trailer", "Transfer-Encoding", "Upgrade",
        ];

        private static readonly string[] NeededByBackOffice = [.. ReservedNames, "Content-Type", "Location", "WWW-Authenticate"];

        private static readonly string[] Modes = [HeaderRuleModes.Set, HeaderRuleModes.Append, HeaderRuleModes.Remove];

        public static bool IsNeededByBackOffice(string name)
            => NeededByBackOffice.Contains(name, StringComparer.OrdinalIgnoreCase);

        public ExtensionDefinition Extension => extension;

        public string ModuleAlias => "Headers";

        public string TableName => HeaderRuleModel.TABLENAME;

        public IEnumerable<HeaderRuleModel> Sort(IEnumerable<HeaderRuleModel> rules) => RuleOrder.Sort(rules);

        public void Normalize(HeaderRuleModel rule)
        {
            rule.HeaderName = (rule.HeaderName ?? string.Empty).Trim();
            rule.Value = rule.Mode == HeaderRuleModes.Remove ? string.Empty : (rule.Value ?? string.Empty).Trim();
            rule.PathPattern = PathPatterns.Normalize(rule.PathPattern);
            rule.ContentTypePattern = (rule.ContentTypePattern ?? string.Empty).Trim();
        }

        public RuleError? Validate(HeaderRuleModel rule)
        {
            if (!HeaderSyntax.IsName(rule.HeaderName) || rule.HeaderName.Length > 255)
                return new RuleError("InvalidHeaderName", "The header name is required and cannot have spaces or accents.", "headerName");

            if (ReservedNames.Contains(rule.HeaderName, StringComparer.OrdinalIgnoreCase))
                return new RuleError("ReservedHeader", "The server manages this header.", "headerName");

            if (!Modes.Contains(rule.Mode))
                return new RuleError("InvalidAction", "The mode must be Set, Append or Remove.", "mode");

            if (rule.Mode != HeaderRuleModes.Remove && (rule.Value.Length == 0 || !HeaderSyntax.IsValue(rule.Value)))
                return new RuleError("InvalidHeaderValue", "The value is required and can only have ASCII characters, in one line, up to 4096.", "value");

            return PathPatterns.Validate(rule.PathPattern) ?? ContentTypes.Validate(rule.ContentTypePattern);
        }
    }
}
