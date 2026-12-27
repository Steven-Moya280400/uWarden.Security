using System.Text;
using Microsoft.AspNetCore.Http;

namespace uWarden.Security.Routing
{
    internal sealed class RedirectTarget
    {
        private readonly string[] _parts;
        private readonly bool _isLocal;

        private RedirectTarget(string[] parts, bool isLocal)
        {
            _parts = parts;
            _isLocal = isLocal;
        }

        public static RedirectTarget? Parse(string? value, int availableWildcards)
        {
            value = (value ?? string.Empty).Trim();

            var isLocal = value.StartsWith('/') && !value.StartsWith("//") && !value.StartsWith("/\\");

            if (!isLocal)
            {
                if (!Uri.TryCreate(value, UriKind.Absolute, out var uri)
                    || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
                    || !value.StartsWith(uri.Scheme + "://", StringComparison.OrdinalIgnoreCase))
                    return null;

                var authorityEnd = value.IndexOfAny(['/', '?', '#', '\\'], uri.Scheme.Length + 3);
                var authority = authorityEnd < 0 ? value : value[..authorityEnd];

                if (authority.Contains('*') || (authorityEnd < 0 && value.EndsWith('*')))
                    return null;
            }

            var parts = value.Split('*');

            return parts.Length - 1 > availableWildcards
                ? null
                : new RedirectTarget(parts.Select(EncodeLiteral).ToArray(), isLocal);
        }

        public string Build(IReadOnlyList<string> captures, PathString pathBase, QueryString query)
        {
            var builder = new StringBuilder(_parts[0]);

            for (var i = 1; i < _parts.Length; i++)
                builder.Append(EncodeCapture(captures[i - 1])).Append(_parts[i]);

            var location = builder.ToString();

            if (_isLocal)
                location = pathBase.ToUriComponent() + "/" + location.TrimStart('/');

            return AppendQuery(location, query);
        }

        private static string AppendQuery(string location, QueryString query)
        {
            if (query.Value is not { Length: > 1 } value)
                return location;

            var fragmentStart = location.IndexOf('#');
            var fragment = fragmentStart < 0 ? string.Empty : location[fragmentStart..];
            var url = fragmentStart < 0 ? location : location[..fragmentStart];

            return url + (url.Contains('?') ? '&' : '?') + value[1..] + fragment;
        }

        private static string EncodeCapture(string value)
            => string.Join('/', value.Split('/').Select(Uri.EscapeDataString));

        private static string EncodeLiteral(string value)
        {
            var builder = new StringBuilder(value.Length);

            foreach (var rune in value.EnumerateRunes())
            {
                if (rune.IsAscii && rune.Value > ' ' && rune.Value != '\\' && rune.Value != 0x7F)
                    builder.Append((char)rune.Value);
                else
                    builder.Append(Uri.EscapeDataString(rune.ToString()));
            }

            return builder.ToString();
        }
    }
}
