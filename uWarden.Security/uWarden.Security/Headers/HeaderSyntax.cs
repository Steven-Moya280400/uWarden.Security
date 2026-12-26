namespace uWarden.Security.Headers
{
    internal static class HeaderSyntax
    {
        private const string TokenSymbols = "!#$%&'*+-.^_`|~";

        public const int MaxValueLength = 4096;

        public static bool IsName(string? value)
            => !string.IsNullOrEmpty(value) && value.All(c => char.IsAsciiLetterOrDigit(c) || TokenSymbols.Contains(c));

        public static bool IsValue(string? value) => value is { Length: <= MaxValueLength } && value.All(c => c is >= ' ' and <= '~');

        public static string[] SplitList(string? value)
            => (value ?? string.Empty)
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();

        public static string? JoinList(IEnumerable<string?>? values)
        {
            var items = SplitList(string.Join(',', values ?? []));
            return items.Length == 0 ? null : string.Join(',', items);
        }
    }
}
