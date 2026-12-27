using System.Text.RegularExpressions;

namespace uWarden.Security.Configuration
{
    internal sealed class WildcardPattern
    {
        public const int MaxLength = 500;
        public const int MaxWildcards = 20;

        private readonly Regex _regex;

        public WildcardPattern(string pattern)
            : this(pattern, suffix: string.Empty)
        { }

        private WildcardPattern(string pattern, string suffix)
        {
            _regex = new Regex(
                @"\A" + Regex.Escape(pattern.Trim()).Replace(@"\*", "(.*)") + suffix + @"\z",
                RegexOptions.NonBacktracking | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Singleline);
        }

        public static bool IsValid(string? pattern)
            => pattern is null || (pattern.Length <= MaxLength && pattern.Count(x => x == '*') <= MaxWildcards);

        public static WildcardPattern ForPath(string pattern)
        {
            pattern = pattern.Trim();
            return pattern.EndsWith('*')
                ? new WildcardPattern(pattern)
                : new WildcardPattern(pattern.TrimEnd('/'), "/?");
        }

        public static WildcardPattern? Optional(string? pattern)
            => string.IsNullOrWhiteSpace(pattern) ? null : new WildcardPattern(pattern);

        public bool IsMatch(string value) => _regex.IsMatch(value);

        public IReadOnlyList<string>? Match(string value)
        {
            var match = _regex.Match(value);
            return match.Success ? match.Groups.Values.Skip(1).Select(x => x.Value).ToArray() : null;
        }
    }
}
