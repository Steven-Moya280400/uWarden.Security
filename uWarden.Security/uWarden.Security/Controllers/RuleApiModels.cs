using uCommons.Core.Controllers;

namespace uWarden.Security.Controllers
{
    public abstract class SecurityRuleApiModel : RuleApiModel
    {
        public bool Enabled { get; set; }
    }

    public class HeaderRuleApiModel : SecurityRuleApiModel
    {
        public int SortOrder { get; set; }

        public string? HeaderName { get; set; }

        public string? Mode { get; set; }

        public string? Value { get; set; }

        public string? PathPattern { get; set; }

        public string? ContentTypePattern { get; set; }
    }

    public class CacheRuleApiModel : SecurityRuleApiModel
    {
        public int SortOrder { get; set; }

        public string? Name { get; set; }

        public string? PathPattern { get; set; }

        public string? ContentTypePattern { get; set; }

        public string? Mode { get; set; }

        public int? MaxAgeSeconds { get; set; }

        public bool Immutable { get; set; }
    }

    public class CorsPolicyApiModel : SecurityRuleApiModel
    {
        public string? Name { get; set; }

        public string? PathPattern { get; set; }

        public string[]? Origins { get; set; }

        public string[]? Methods { get; set; }

        public string[]? Headers { get; set; }

        public string[]? ExposedHeaders { get; set; }

        public bool AllowCredentials { get; set; }

        public int? MaxAgeSeconds { get; set; }
    }

    public class CookieRuleApiModel : SecurityRuleApiModel
    {
        public int SortOrder { get; set; }

        public string? NamePattern { get; set; }

        public bool Secure { get; set; }

        public bool HttpOnly { get; set; }

        public string? SameSite { get; set; }
    }

    public class SecuritySettingsApiModel
    {
        public required SecurityMiddlewareOptions Values { get; set; }

        public int Version { get; set; }
    }
}
