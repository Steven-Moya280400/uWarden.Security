using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using uWarden.Security.Configuration;
using uWarden.Security.Middlewares;
using uWarden.Security.Models;
using Xunit;

namespace uWarden.Security.Tests
{
    public class SecurityMiddlewareTests
    {
        private static async Task<HttpResponseMessage> SendAsync(
            SecurityMiddlewareOptions options, StoredConfiguration stored, string method, string path)
        {
            var builder = WebApplication.CreateSlimBuilder();
            builder.Logging.ClearProviders();
            builder.WebHost.UseUrls("http://127.0.0.1:0");
            builder.Services.AddSingleton(Create.Provider(new FakeStore { Stored = stored }, new FakeOptions(options)));

            await using var app = builder.Build();
            app.UseMiddleware<SecurityMiddleware>();
            app.Run(context =>
            {
                context.Response.ContentType = "text/html; charset=utf-8";
                context.Response.Headers["X-Powered-By"] = "test";
                return context.Response.WriteAsync("ok");
            });
            await app.StartAsync();

            var address = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.First();
            using var client = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false });
            return await client.SendAsync(new HttpRequestMessage(new HttpMethod(method), address + path));
        }

        private static RouteRuleModel Route(int order, string pattern, string? methods = null, int? status = null, bool enabled = true, string action = "Block")
            => new() { Id = Guid.NewGuid(), SortOrder = order, Pattern = pattern, Methods = methods, StatusCode = status, Enabled = enabled, Action = action };

        [Theory]
        [InlineData("GET", "/page", 200)]
        [InlineData("GET", "/secret/x", 404)]
        [InlineData("GET", "/form", 200)]
        [InlineData("POST", "/form", 403)]
        [InlineData("GET", "/off", 200)]
        [InlineData("GET", "/moved", 200)]
        [InlineData("GET", "/odd", 403)]
        public async Task Applies_stored_route_rules(string method, string path, int expected)
        {
            var stored = new StoredConfiguration([], [],
            [
                Route(2, "/secret/*", status: 410),
                Route(1, "/secret/*", status: 404),
                Route(3, "/form", "PUT, post"),
                Route(4, "/off", enabled: false),
                Route(5, "/moved", action: "Redirect"),
                Route(6, "/odd", status: 200),
            ]);

            Assert.Equal(expected, (int)(await SendAsync(new(), stored, method, path)).StatusCode);
        }

        [Theory]
        [InlineData("/old/x?q=1", 302, "/new/x?q=1")]
        [InlineData("/old/%c3%b1%20x", 302, "/new/%C3%B1%20x")]
        [InlineData("/old/%2e%2e%5cx", 200, null)]
        [InlineData("/About", 301, "/about")]
        [InlineData("/about", 200, null)]
        public async Task Redirects(string path, int status, string? location)
        {
            var old = Route(1, "/old/*", status: 302, action: "Redirect");
            old.Target = "/new/*";
            var about = Route(2, "/about", action: "Redirect");
            about.Target = "/about";

            var response = await SendAsync(new(), new([], [], [old, about]), "GET", path);

            Assert.Equal(status, (int)response.StatusCode);
            Assert.Equal(location, response.Headers.Location?.OriginalString);
        }

        [Fact]
        public async Task Applies_header_rules_after_the_configured_headers()
        {
            HeaderRuleModel Rule(int order, string mode, string name, string value = "", string path = "", string type = "")
                => new() { Id = Guid.NewGuid(), Enabled = true, SortOrder = order, Mode = mode, HeaderName = name, Value = value, PathPattern = path, ContentTypePattern = type };

            var response = await SendAsync(new(), new([],
            [
                Rule(1, "Set", "X-Frame-Options", "DENY"),
                Rule(2, "Append", "X-List", "a"),
                Rule(3, "Append", "X-List", "b", type: "text/html*"),
                Rule(4, "Set", "X-Json", "1", type: "application/json*"),
                Rule(5, "Set", "X-Other", "1", path: "/other"),
                Rule(6, "Remove", "Referrer-Policy"),
            ], []), "GET", "/page");

            Assert.Equal("DENY", response.Headers.GetValues("X-Frame-Options").Single());
            Assert.Equal("a,b", string.Join(",", response.Headers.GetValues("X-List")).Replace(" ", ""));
            Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
            foreach (var name in new[] { "X-Json", "X-Other", "Referrer-Policy", "X-Powered-By", "Strict-Transport-Security" })
                Assert.False(response.Headers.Contains(name), name);
        }

        [Fact]
        public async Task Enforces_configured_restrictions()
        {
            Assert.Equal(405, (int)(await SendAsync(new() { MethodRestrictionsEnabled = true, AllowedMethods = ["GET"] }, StoredConfiguration.Empty, "POST", "/")).StatusCode);
            Assert.Equal(403, (int)(await SendAsync(new() { BlockedPaths = ["admin"] }, StoredConfiguration.Empty, "GET", "/admin/x")).StatusCode);
            Assert.Equal(200, (int)(await SendAsync(new() { BlockedPaths = ["admin"] }, StoredConfiguration.Empty, "GET", "/administrator")).StatusCode);
            Assert.Equal(400, (int)(await SendAsync(new() { QueryFilteringEnabled = true, BlockedQueryPatterns = ["<script"] }, StoredConfiguration.Empty, "GET", "/?q=<script")).StatusCode);
            Assert.Equal(403, (int)(await SendAsync(new() { IpRestrictionsEnabled = true, BlockedIps = ["127.0.0.0/8"] }, StoredConfiguration.Empty, "GET", "/")).StatusCode);
            Assert.Equal(308, (int)(await SendAsync(new() { EnforceHttps = true }, StoredConfiguration.Empty, "GET", "/")).StatusCode);
        }

        [Fact]
        public async Task Does_nothing_when_disabled()
        {
            var response = await SendAsync(new() { Enabled = false, BlockedPaths = ["/a"] }, StoredConfiguration.Empty, "GET", "/a");

            Assert.Equal(200, (int)response.StatusCode);
            Assert.False(response.Headers.Contains("X-Frame-Options"));
        }
    }
}
