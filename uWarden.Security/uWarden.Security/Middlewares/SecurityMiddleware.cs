using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.Options;
using System.Net;

namespace uWarden.Security.Middlewares
{
    public class SecurityMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly IOptionsMonitor<SecurityMiddlewareOptions> _options;

        public SecurityMiddleware(RequestDelegate next, IOptionsMonitor<SecurityMiddlewareOptions> options)
        {
            _next = next;
            _options = options;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            var options = _options.CurrentValue;

            if (!options.Enabled)
            {
                await _next(context);
                return;
            }

            // Register response headers before processing the request.
            context.Response.OnStarting(() =>
            {
                ApplyResponseHeaders(context, options);
                return Task.CompletedTask;
            });

            // HTTPS enforcement.
            if (options.EnforceHttps && !context.Request.IsHttps)
            {
                var httpsUrl =
                    $"https://{context.Request.Host}" +
                    $"{context.Request.PathBase}" +
                    $"{context.Request.Path}" +
                    $"{context.Request.QueryString}";

                context.Response.StatusCode =
                    StatusCodes.Status308PermanentRedirect;

                context.Response.Headers.Location = httpsUrl;
                return;
            }

            // IP restrictions.
            if (options.IpRestrictionsEnabled)
            {
                var remoteIp = context.Connection.RemoteIpAddress;

                if (remoteIp is null)
                {
                    context.Response.StatusCode =
                        StatusCodes.Status403Forbidden;
                    return;
                }

                var ip = NormalizeIp(remoteIp);

                var isBlocked = options.BlockedIps.Any(
                    rule => MatchesIp(ip, rule));

                if (isBlocked)
                {
                    context.Response.StatusCode =
                        StatusCodes.Status403Forbidden;
                    return;
                }

                if (options.AllowedIps.Count > 0)
                {
                    var isAllowed = options.AllowedIps.Any(
                        rule => MatchesIp(ip, rule));

                    if (!isAllowed)
                    {
                        context.Response.StatusCode =
                            StatusCodes.Status403Forbidden;
                        return;
                    }
                }
            }

            // Blocked paths.
            if (options.BlockedPaths.Any(path =>
                    context.Request.Path.StartsWithSegments(
                        path,
                        StringComparison.OrdinalIgnoreCase)))
            {
                context.Response.StatusCode =
                    StatusCodes.Status403Forbidden;
                return;
            }

            // HTTP Method restrictions.
            if (options.MethodRestrictionsEnabled &&
                !options.AllowedMethods.Contains(
                    context.Request.Method,
                    StringComparer.OrdinalIgnoreCase))
            {
                context.Response.StatusCode =
                    StatusCodes.Status405MethodNotAllowed;

                context.Response.Headers.Allow =
                    string.Join(", ", options.AllowedMethods);

                return;
            }

            // Query string filtering.
            if (options.QueryFilteringEnabled)
            {
                var query = context.Request.QueryString.Value ?? "";

                var isBlocked = options.BlockedQueryPatterns.Any(
                    pattern => query.Contains(
                        pattern,
                        StringComparison.OrdinalIgnoreCase));

                if (isBlocked)
                {
                    context.Response.StatusCode =
                        StatusCodes.Status400BadRequest;
                    return;
                }
            }

            // Request body size.
            if (options.MaxRequestBodySizeBytes.HasValue)
            {
                var maxSize = options.MaxRequestBodySizeBytes.Value;

                if (context.Request.ContentLength.HasValue &&
                    context.Request.ContentLength.Value > maxSize)
                {
                    context.Response.StatusCode =
                        StatusCodes.Status413PayloadTooLarge;
                    return;
                }

                var sizeFeature =
                    context.Features.Get<IHttpMaxRequestBodySizeFeature>();

                if (sizeFeature is { IsReadOnly: false })
                {
                    sizeFeature.MaxRequestBodySize = maxSize;
                }
            }

            await _next(context);
        }

        private static void ApplyResponseHeaders(
            HttpContext context,
            SecurityMiddlewareOptions options)
        {
            var headers = context.Response.Headers;

            // Remove unwanted headers.
            foreach (var header in options.RemoveHeaders)
            {
                headers.Remove(header);
            }

            // X-Content-Type-Options.
            if (options.XContentTypeOptionsEnabled)
            {
                headers["X-Content-Type-Options"] = "nosniff";
            }

            // X-Frame-Options.
            if (options.XFrameOptionsEnabled)
            {
                headers["X-Frame-Options"] = options.XFrameOptions;
            }

            // Referrer Policy.
            if (options.ReferrerPolicyEnabled)
            {
                headers["Referrer-Policy"] = options.ReferrerPolicy;
            }

            // Permissions Policy.
            if (options.PermissionsPolicyEnabled)
            {
                headers["Permissions-Policy"] =
                    options.PermissionsPolicy;
            }

            // HSTS should only be emitted over HTTPS.
            if (options.HstsEnabled && context.Request.IsHttps)
            {
                var hsts = $"max-age={options.HstsMaxAge}";

                if (options.IncludeSubDomains)
                {
                    hsts += "; includeSubDomains";
                }

                headers["Strict-Transport-Security"] = hsts;
            }

            // Content Security Policy.
            if (options.CspEnabled &&
                !string.IsNullOrWhiteSpace(options.ContentSecurityPolicy))
            {
                var headerName = options.CspReportOnly
                    ? "Content-Security-Policy-Report-Only"
                    : "Content-Security-Policy";

                headers[headerName] = options.ContentSecurityPolicy;
            }

            // Custom headers.
            foreach (var header in options.CustomHeaders)
            {
                headers[header.Key] = header.Value;
            }
        }

        private static IPAddress NormalizeIp(IPAddress ip)
        {
            return ip.IsIPv4MappedToIPv6
                ? ip.MapToIPv4()
                : ip;
        }

        private static bool MatchesIp(IPAddress address, string rule)
        {
            if (string.IsNullOrWhiteSpace(rule))
                return false;

            var parts = rule.Split('/', 2);

            if (!IPAddress.TryParse(parts[0], out var network))
                return false;

            address = NormalizeIp(address);
            network = NormalizeIp(network);

            var addressBytes = address.GetAddressBytes();
            var networkBytes = network.GetAddressBytes();

            if (addressBytes.Length != networkBytes.Length)
                return false;

            if (parts.Length == 1)
                return address.Equals(network);

            if (!int.TryParse(parts[1], out var prefix))
                return false;

            var totalBits = addressBytes.Length * 8;

            if (prefix < 0 || prefix > totalBits)
                return false;

            var fullBytes = prefix / 8;
            var remainingBits = prefix % 8;

            for (var i = 0; i < fullBytes; i++)
            {
                if (addressBytes[i] != networkBytes[i])
                    return false;
            }

            if (remainingBits > 0)
            {
                var mask = (byte)(0xFF << (8 - remainingBits));

                if ((addressBytes[fullBytes] & mask) !=
                    (networkBytes[fullBytes] & mask))
                    return false;
            }

            return true;
        }
    }
}
