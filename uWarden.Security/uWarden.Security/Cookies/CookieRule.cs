using uWarden.Security.Configuration;
using uWarden.Security.Models;
using uWarden.Security.Rules;
using SetCookie = Microsoft.Net.Http.Headers.SetCookieHeaderValue;
using SameSiteMode = Microsoft.Net.Http.Headers.SameSiteMode;

namespace uWarden.Security.Cookies
{
    internal sealed class CookieRule
    {
        private readonly WildcardPattern _name;
        private readonly bool _secure;
        private readonly bool _httpOnly;
        private readonly SameSiteMode? _sameSite;

        private CookieRule(CookieRuleModel model, SameSiteMode? sameSite)
        {
            _name = new WildcardPattern(model.NamePattern);
            _secure = model.Secure;
            _httpOnly = model.HttpOnly;
            _sameSite = sameSite;
        }

        public static RuleError? TryCreate(CookieRuleModel model, out CookieRule? rule)
        {
            rule = null;

            if (string.IsNullOrWhiteSpace(model.NamePattern) || model.NamePattern.Length > 255 || !WildcardPattern.IsValid(model.NamePattern))
                return new RuleError("InvalidCookieName", "The cookie name is required and cannot exceed 255 characters or 20 wildcards.", "namePattern");

            SameSiteMode? sameSite = null;

            if (!string.IsNullOrEmpty(model.SameSite))
            {
                sameSite = model.SameSite switch
                {
                    "Strict" => SameSiteMode.Strict,
                    "Lax" => SameSiteMode.Lax,
                    "None" => SameSiteMode.None,
                    _ => null,
                };

                if (sameSite is null)
                    return new RuleError("InvalidSameSite", "SameSite must be Strict, Lax, None or empty.", "sameSite");

                if (sameSite == SameSiteMode.None && !model.Secure)
                    return new RuleError("SameSiteNoneNeedsSecure", "Browsers reject SameSite=None without Secure.", "sameSite");
            }

            rule = new CookieRule(model, sameSite);
            return null;
        }

        public static string?[] Apply(IReadOnlyList<CookieRule> rules, IEnumerable<string?> setCookies, string? backOfficeCookie = null)
            => setCookies.Select(header =>
            {
                if (!SetCookie.TryParse(header, out var cookie))
                    return header;

                var name = cookie.Name.ToString();

                // The session of the backoffice relies on the SameSite that Umbraco gives it. Long cookies are split into name + C1, C2...
                if (!string.IsNullOrEmpty(backOfficeCookie) && name.StartsWith(backOfficeCookie, StringComparison.Ordinal))
                    return header;

                if (rules.FirstOrDefault(x => x._name.IsMatch(name)) is not { } rule)
                    return header;

                cookie.Secure |= rule._secure;
                cookie.HttpOnly |= rule._httpOnly;

                if (rule._sameSite is { } sameSite && !(sameSite == SameSiteMode.Lax && cookie.SameSite == SameSiteMode.Strict))
                    cookie.SameSite = sameSite;

                return cookie.ToString();
            }).ToArray();
    }
}
