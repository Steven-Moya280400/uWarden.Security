using System.Text.RegularExpressions;

namespace uWarden.Security.Configuration
{
    internal static partial class RequestPath
    {
        private static readonly char[] Separators = ['/', '\\'];

        public static bool HasShortName(string path)
            => OperatingSystem.IsWindows() && path.Contains('~') && path.Split('/').Any(ShortName().IsMatch);

        [GeneratedRegex(@"\A(?=[^.]{3,8}(\.|\z))[^.~]+~[0-9]+(\.[^.]{0,3})?\z", RegexOptions.CultureInvariant)]
        private static partial Regex ShortName();

        public static string Normalize(string? path)
        {
            if (string.IsNullOrEmpty(path))
                return "/";

            if (path.Contains('%'))
            {
                path = path
                    .Replace("%2f", "/", StringComparison.OrdinalIgnoreCase)
                    .Replace("%5c", "/", StringComparison.OrdinalIgnoreCase);
            }

            var segments = new List<string>();

            foreach (var part in path.Split(Separators))
            {
                var segment = part;

                if (OperatingSystem.IsWindows() && !segment.Contains('*') && segment.TrimEnd(' ') is not ("." or ".."))
                    segment = segment.TrimEnd('.', ' ');

                switch (segment.TrimEnd(' '))
                {
                    case "" or ".":
                        break;
                    case "..":
                        if (segments.Count > 0)
                            segments.RemoveAt(segments.Count - 1);
                        break;
                    default:
                        segments.Add(segment);
                        break;
                }
            }

            var normalized = string.Join('/', segments);

            if (path[0] != '*')
                normalized = "/" + normalized;

            return segments.Count > 0 && path[^1] is '/' or '\\' && !normalized.EndsWith('/') ? normalized + "/" : normalized;
        }
    }
}
