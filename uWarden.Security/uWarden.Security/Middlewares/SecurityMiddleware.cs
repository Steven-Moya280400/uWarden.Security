using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Umbraco.Cms.Core;
using uWarden.Security.Caching;
using uWarden.Security.Configuration;
using uWarden.Security.Cookies;
using uWarden.Security.Routing;

namespace uWarden.Security.Middlewares
{
    internal sealed class SecurityMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly SecurityConfigurationProvider _configuration;

        private readonly IOptionsMonitor<CookieAuthenticationOptions> _cookieOptions;

        private readonly CorsService _corsService;

        public SecurityMiddleware(
            RequestDelegate next,
            SecurityConfigurationProvider configuration,
            IOptionsMonitor<CookieAuthenticationOptions> cookieOptions,
            ILoggerFactory loggerFactory)
        {
            _next = next;
            _configuration = configuration;
            _cookieOptions = cookieOptions;
            _corsService = new CorsService(Options.Create(new CorsOptions()), loggerFactory);
        }

        public async Task InvokeAsync(HttpContext context)
        {
            var snapshot = await _configuration.GetAsync();
            var options = snapshot.Options;

            if (!options.Enabled)
            {
                await _next(context);
                return;
            }

            var path = RequestPath.Normalize(context.Request.Path.Value);
            var requestPath = new PathString(path);

            context.Response.OnStarting(() =>
            {
                ApplyResponseHeaders(context, snapshot, path);
                return Task.CompletedTask;
            });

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

            if (options.IpRestrictionsEnabled &&
                !snapshot.IsIpAllowed(context.Connection.RemoteIpAddress))
            {
                context.Response.StatusCode =
                    StatusCodes.Status403Forbidden;
                return;
            }

            if (snapshot.BlockedPaths.Any(blocked =>
                    requestPath.StartsWithSegments(
                        blocked,
                        StringComparison.OrdinalIgnoreCase)))
            {
                context.Response.StatusCode =
                    StatusCodes.Status403Forbidden;
                return;
            }

            if ((snapshot.BlockedPaths.Count > 0 || snapshot.RouteRules.HasBlocks) && RequestPath.HasShortName(path))
            {
                context.Response.StatusCode =
                    StatusCodes.Status404NotFound;
                return;
            }

            if (ApplyCors(context, snapshot, path))
                return;

            if (snapshot.RouteRules.Match(context.Request.Method, requestPath) is { } match &&
                ApplyRouteRule(context, match))
            {
                return;
            }

            var isBackOffice = BackOfficePaths.Contains(requestPath);

            if (options.MethodRestrictionsEnabled &&
                !isBackOffice &&
                !snapshot.AllowedMethods.Contains(
                    context.Request.Method,
                    StringComparer.OrdinalIgnoreCase))
            {
                context.Response.StatusCode =
                    StatusCodes.Status405MethodNotAllowed;

                context.Response.Headers.Allow =
                    string.Join(", ", snapshot.AllowedMethods);

                return;
            }

            if (options.QueryFilteringEnabled && !isBackOffice)
            {
                var query = context.Request.QueryString.Value ?? "";

                var decodedQuery = Uri.UnescapeDataString(query.Replace('+', ' '));

                var isBlocked = options.BlockedQueryPatterns.Any(
                    pattern => !string.IsNullOrEmpty(pattern) &&
                        (query.Contains(pattern, StringComparison.OrdinalIgnoreCase) ||
                        decodedQuery.Contains(pattern, StringComparison.OrdinalIgnoreCase)));

                if (isBlocked)
                {
                    context.Response.StatusCode =
                        StatusCodes.Status400BadRequest;
                    return;
                }
            }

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

        private bool ApplyCors(HttpContext context, SecuritySnapshot snapshot, string path)
        {
            var request = context.Request;

            if (snapshot.CorsRules.Count == 0 ||
                BackOfficePaths.Contains(path) ||
                snapshot.CorsRules.FirstOrDefault(x => x.AppliesTo(path)) is not { } rule)
                return false;

            if (!rule.Policy.AllowAnyOrigin)
            {
                context.Response.OnStarting(() =>
                {
                    var vary = context.Response.Headers.GetCommaSeparatedValues("Vary");

                    if (!vary.Contains(CorsConstants.Origin, StringComparer.OrdinalIgnoreCase) && !vary.Contains("*"))
                        context.Response.Headers.Append("Vary", CorsConstants.Origin);

                    return Task.CompletedTask;
                });
            }

            if (!request.Headers.ContainsKey(CorsConstants.Origin))
                return false;

            var result = _corsService.EvaluatePolicy(context, rule.Policy);

            if (result.IsPreflightRequest)
            {
                _corsService.ApplyResult(result, context.Response);
                context.Response.StatusCode = StatusCodes.Status204NoContent;
                return true;
            }

            context.Response.OnStarting(() =>
            {
                _corsService.ApplyResult(result, context.Response);
                return Task.CompletedTask;
            });

            return false;
        }

        private static bool ApplyRouteRule(HttpContext context, RouteRuleMatch match)
        {
            var request = context.Request;

            if (match.Rule.Target is { } target)
            {
                var location = target.Build(match.Captures, request.PathBase, request.QueryString);

                var current = request.PathBase.ToUriComponent() + request.Path.ToUriComponent() + request.QueryString.ToUriComponent();

                if (location == current ||
                    location == $"{request.Scheme}://{request.Host.ToUriComponent()}{current}")
                    return false;

                context.Response.Headers.Location = location;
            }

            context.Response.StatusCode = match.Rule.StatusCode;
            return true;
        }

        private void ApplyResponseHeaders(
            HttpContext context,
            SecuritySnapshot snapshot,
            string path)
        {
            var headers = context.Response.Headers;

            if (snapshot.CookieRules.Count > 0 && headers.SetCookie.Count > 0 && !BackOfficePaths.Contains(path))
                headers.SetCookie = CookieRule.Apply(
                    snapshot.CookieRules,
                    headers.SetCookie,
                    _cookieOptions.Get(Constants.Security.BackOfficeAuthenticationType).Cookie.Name);

            if (snapshot.CacheRules.Count > 0 && CacheRule.CanApplyTo(context, path))
                snapshot.CacheRules.FirstOrDefault(x => x.AppliesTo(context, path))?.Apply(context);

            foreach (var header in snapshot.Headers)
            {
                if (!header.AppliesTo(context, path))
                    continue;

                switch (header.Mode)
                {
                    case HeaderMode.Set:
                        headers[header.Name] = header.Value;
                        break;
                    case HeaderMode.Append:
                        headers.Append(header.Name, header.Value);
                        break;
                    case HeaderMode.Remove:
                        headers.Remove(header.Name);
                        break;
                }
            }
        }
    }
}
