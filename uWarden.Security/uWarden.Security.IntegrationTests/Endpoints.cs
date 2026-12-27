using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using uWarden.Security.Controllers;

namespace uWarden.Security.IntegrationTests
{
    public sealed record PackageEndpoint(string Method, string Path, RouteEndpoint Endpoint);

    internal static class Endpoints
    {
        public static readonly string[] Resources = ["route-rules", "header-rules", "cache-rules", "cors-policies", "cookie-rules"];

        public static IReadOnlyList<PackageEndpoint> Of(UmbracoSite site, Guid id)
            => site.Services.GetRequiredService<IEnumerable<EndpointDataSource>>()
                .SelectMany(x => x.Endpoints).OfType<RouteEndpoint>()
                .Where(x => x.Metadata.GetMetadata<ControllerActionDescriptor>()?.ControllerTypeInfo.Assembly == typeof(SecurityControllerBase).Assembly)
                .SelectMany(x => (x.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods ?? ["GET"]).Select(method => new PackageEndpoint(
                    method, "/" + x.RoutePattern.RawText!.TrimStart('/').Replace("{id:guid}", id.ToString()), x)))
                .Distinct().ToList();

        public static JsonObject ValidBody(string path)
        {
            var name = "t" + Guid.NewGuid().ToString("N");

            foreach (var resource in Resources)
            {
                if (path.Contains(resource))
                    return ValidRule(resource, name);
            }

            return new JsonObject { ["version"] = 0, ["values"] = new JsonObject() };
        }

        public static JsonObject ValidRule(string resource, string name) => resource switch
        {
            "route-rules" => new() { ["name"] = name, ["enabled"] = true, ["action"] = "Block", ["pattern"] = "/" + name, ["sortOrder"] = 10 },
            "header-rules" => new() { ["enabled"] = true, ["headerName"] = "X-" + name, ["mode"] = "Set", ["value"] = "1", ["pathPattern"] = "/" + name, ["sortOrder"] = 10 },
            "cache-rules" => new() { ["name"] = name, ["enabled"] = true, ["mode"] = "NoStore", ["pathPattern"] = "/" + name, ["sortOrder"] = 10 },
            "cors-policies" => new() { ["name"] = name, ["enabled"] = true, ["origins"] = new JsonArray("https://example.test"), ["pathPattern"] = "/" + name },
            "cookie-rules" => new() { ["enabled"] = true, ["namePattern"] = name, ["secure"] = true, ["httpOnly"] = true, ["sameSite"] = "Lax", ["sortOrder"] = 10 },
            _ => throw new ArgumentOutOfRangeException(nameof(resource)),
        };

        public static async Task<string> StateAsync(UmbracoSite site)
        {
            var parts = await Task.WhenAll(Resources.Append("settings").Select(async x =>
                await (await site.Admin.SendAsync("GET", UmbracoSite.Api + x)).Content.ReadAsStringAsync()));
            return string.Join('\n', parts);
        }

        public static async Task<JsonObject> JsonAsync(this HttpResponseMessage response)
            => JsonNode.Parse(await response.Content.ReadAsStringAsync())!.AsObject();
    }
}
