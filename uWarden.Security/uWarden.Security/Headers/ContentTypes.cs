using uWarden.Security.Configuration;
using uWarden.Security.Rules;

namespace uWarden.Security.Headers
{
    internal static class ContentTypes
    {
        public static RuleError? Validate(string pattern)
            => pattern.Length > 255 || !WildcardPattern.IsValid(pattern)
                ? new RuleError("InvalidContentType", "The content type cannot exceed 255 characters or 20 wildcards.", "contentTypePattern")
                : null;

        public static bool IsMatch(WildcardPattern? pattern, string? contentType)
        {
            if (pattern is null)
                return true;

            contentType ??= string.Empty;
            return pattern.IsMatch(contentType) || pattern.IsMatch(contentType.Split(';')[0].Trim());
        }
    }
}
