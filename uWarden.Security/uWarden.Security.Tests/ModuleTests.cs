using System.Net;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using uWarden.Security.Caching;
using uWarden.Security.Configuration;
using uWarden.Security.Cookies;
using uWarden.Security.Cors;
using uWarden.Security.Headers;
using uWarden.Security.Middlewares;
using uWarden.Security.Models;
using uWarden.Security.Settings;
using Xunit;

namespace uWarden.Security.Tests
{
    public class ModuleTests
    {
        private static async Task<HttpResponseMessage> SendAsync(
            StoredConfiguration stored,
            string method,
            string path,
            Action<HttpContext>? respond = null,
            SecurityMiddlewareOptions? options = null,
            params (string Name, string Value)[] headers)
        {
            var builder = WebApplication.CreateSlimBuilder();
            builder.Logging.ClearProviders();
            builder.WebHost.UseUrls("http://127.0.0.1:0");
            builder.Services.AddSingleton(Create.Provider(new FakeStore { Stored = stored }, new FakeOptions(options ?? new())));

            await using var app = builder.Build();
            app.UseMiddleware<SecurityMiddleware>();
            app.Run(context =>
            {
                context.Response.ContentType = "text/html; charset=utf-8";
                respond?.Invoke(context);
                return Task.CompletedTask;
            });
            await app.StartAsync();

            var address = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.First();
            using var client = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false });
            var request = new HttpRequestMessage(new HttpMethod(method), address + path);
            foreach (var (name, value) in headers) request.Headers.TryAddWithoutValidation(name, value);
            return await client.SendAsync(request);
        }

        private static string? Header(HttpResponseMessage response, string name)
            => response.Headers.NonValidated.TryGetValues(name, out var values) || response.Content.Headers.NonValidated.TryGetValues(name, out values)
                ? string.Join(", ", values)
                : null;

        private static CacheRuleModel Cache(int order, string mode, string path = "", string type = "", int? maxAge = 60, bool immutable = false)
            => new() { Id = Guid.NewGuid(), Enabled = true, SortOrder = order, Name = "x", Mode = mode, PathPattern = path, ContentTypePattern = type, MaxAgeSeconds = maxAge, Immutable = immutable };

        private static StoredConfiguration Caches(params CacheRuleModel[] rules) => new([], [], []) { CacheRules = rules };

        [Theory]
        [InlineData("GET", "/media/a", "public, max-age=60, immutable")]
        [InlineData("HEAD", "/media/a", "public, max-age=60, immutable")]
        [InlineData("POST", "/media/a", null)]
        [InlineData("GET", "/page", "no-cache")]
        [InlineData("GET", "/umbraco/login", null)]
        [InlineData("GET", "/umbraco/delivery/api", "no-cache")]
        public async Task The_first_cache_rule_that_matches_is_applied(string method, string path, string? expected)
        {
            var stored = Caches(Cache(2, "NoCache", type: "text/html"), Cache(1, "Public", "/media/*", immutable: true));

            Assert.Equal(expected, Header(await SendAsync(stored, method, path), "Cache-Control"));
        }

        [Fact]
        public async Task Cache_rules_never_share_personal_content()
        {
            var stored = Caches(Cache(1, "Public"));
            async Task<string?> Send(Action<HttpContext> respond, params (string, string)[] headers)
                => Header(await SendAsync(stored, "GET", "/", respond, headers: headers), "Cache-Control");

            Assert.Equal("public, max-age=60", await Send(_ => { }));
            Assert.Null(await Send(x => x.Response.StatusCode = 404));
            Assert.Null(await Send(x => x.Response.Cookies.Append("a", "b")));
            Assert.Null(await Send(x => x.User = new ClaimsPrincipal(new ClaimsIdentity("test"))));
            Assert.Null(await Send(_ => { }, ("Cookie", "UMB_PREVIEW=preview")));
            Assert.Equal("no-cache, no-store", await Send(x => x.Response.Headers.CacheControl = "no-cache, no-store"));
            Assert.Equal("private", await Send(x => x.Response.Headers.CacheControl = "private"));
        }

        private static CorsPolicyModel Cors(string origins, string path = "", bool credentials = false, string? methods = null, bool enabled = true)
            => new() { Id = Guid.NewGuid(), Enabled = enabled, Name = "x", Origins = origins, PathPattern = path, AllowCredentials = credentials, Methods = methods, MaxAgeSeconds = 600 };

        private static StoredConfiguration CorsPolicies(params CorsPolicyModel[] rules) => new([], [], []) { CorsPolicies = rules };

        [Theory]
        [InlineData("/page", "https://a.com", "https://a.com")]
        [InlineData("/page", "https://b.com", null)]
        [InlineData("/page", "http://a.com", null)]
        [InlineData("/api/x", "https://b.com", "*")]
        [InlineData("/sub/x", "https://www.c.com", "https://www.c.com")]
        [InlineData("/sub/x", "https://c.com", null)]
        [InlineData("/sub/x", "https://evilc.com", null)]
        [InlineData("/umbraco/management/api", "https://a.com", null)]
        [InlineData("/umbraco/delivery/api", "https://a.com", "https://a.com")]
        public async Task The_most_specific_cors_policy_decides(string path, string origin, string? expected)
        {
            var stored = CorsPolicies(Cors("https://a.com", credentials: true), Cors("*", "/api/*"), Cors("https://*.c.com", "/sub/*"));

            var response = await SendAsync(stored, "GET", path, headers: ("Origin", origin));

            Assert.Equal(200, (int)response.StatusCode);
            Assert.Equal(expected, Header(response, "Access-Control-Allow-Origin"));
        }

        [Theory]
        [InlineData("/page", "https://a.com", "Origin")]
        [InlineData("/page", "https://b.com", "Origin")]
        [InlineData("/page", null, "Origin")]
        [InlineData("/api/x", "https://b.com", null)]
        public async Task Responses_that_depend_on_the_origin_say_so(string path, string? origin, string? expected)
        {
            var stored = CorsPolicies(Cors("https://a.com"), Cors("*", "/api/*"));
            (string, string)[] headers = origin is null ? [] : [("Origin", origin)];

            Assert.Equal(expected, Header(await SendAsync(stored, "GET", path, headers: headers), "Vary"));
        }

        [Fact]
        public async Task Preflight_requests_are_answered_before_the_other_restrictions()
        {
            var block = new RouteRuleModel { Id = Guid.NewGuid(), Enabled = true, Pattern = "/api/*", Action = "Block", Methods = "OPTIONS" };
            var stored = new StoredConfiguration([], [], [block]) { CorsPolicies = [Cors("https://a.com", methods: "GET,PUT")] };
            var options = new SecurityMiddlewareOptions { MethodRestrictionsEnabled = true, AllowedMethods = ["GET", "PUT"] };

            var response = await SendAsync(stored, "OPTIONS", "/api/x", options: options, headers:
                [("Origin", "https://a.com"), ("Access-Control-Request-Method", "PUT"), ("Access-Control-Request-Headers", "x-a")]);

            Assert.Equal(204, (int)response.StatusCode);
            Assert.Equal("https://a.com", Header(response, "Access-Control-Allow-Origin"));
            Assert.Contains("PUT", Header(response, "Access-Control-Allow-Methods"));
            Assert.Equal("x-a", Header(response, "Access-Control-Allow-Headers"));
            Assert.Equal("600", Header(response, "Access-Control-Max-Age"));
        }

        [Theory]
        [InlineData("https://a.com,http://localhost:3000", false, null)]
        [InlineData("*", false, null)]
        [InlineData("*", true, "CredentialsWithAnyOrigin")]
        [InlineData("https://*.a.com", true, null)]
        [InlineData("https://*.com", false, "InvalidOrigins")]
        [InlineData("https://a*.com", false, "InvalidOrigins")]
        [InlineData("https://a.com/path", false, "InvalidOrigins")]
        [InlineData("https://user@a.com", false, "InvalidOrigins")]
        [InlineData("a.com", false, "InvalidOrigins")]
        [InlineData("null", false, "InvalidOrigins")]
        [InlineData("", false, "InvalidOrigins")]
        public void Cors_validation(string origins, bool credentials, string? error)
            => Assert.Equal(error, new CorsPolicyDefinition(Create.Extension()).Validate(Cors(origins, credentials: credentials))?.Code);

        [Fact]
        public void Cors_policies_are_cleaned_before_saving()
        {
            var rule = Cors(" https://A.com/ , https://a.com", methods: "get, Put");
            new CorsPolicyDefinition(Create.Extension()).Normalize(rule);

            Assert.Equal(("https://a.com", "GET,PUT", true), (rule.Origins, rule.Methods, rule.IsDefault));
        }

        [Fact]
        public async Task Cookie_rules_only_add_protections()
        {
            CookieRuleModel Rule(int order, string name, bool secure, bool httpOnly, string sameSite)
                => new() { Id = Guid.NewGuid(), Enabled = true, SortOrder = order, NamePattern = name, Secure = secure, HttpOnly = httpOnly, SameSite = sameSite };

            var stored = new StoredConfiguration([], [], [])
            {
                CookieRules = [Rule(2, "*", false, true, ""), Rule(1, "track*", true, false, "None")],
            };
            void Respond(HttpContext x)
            {
                x.Response.Headers.Append("Set-Cookie", "tracker=1; path=/; max-age=5; partitioned");
                x.Response.Headers.Append("Set-Cookie", "other=a%20b; secure; samesite=lax");
            }

            var cookies = (await SendAsync(stored, "GET", "/", Respond)).Headers.GetValues("Set-Cookie").ToArray();
            Assert.Equal("tracker=1; max-age=5; path=/; secure; samesite=none; partitioned", cookies[0]);
            Assert.Equal("other=a%20b; secure; samesite=lax; httponly", cookies[1]);

            cookies = (await SendAsync(stored, "GET", "/umbraco/login", Respond)).Headers.GetValues("Set-Cookie").ToArray();
            Assert.Equal("other=a%20b; secure; samesite=lax", cookies[1]);

            Assert.Equal("SameSiteNoneNeedsSecure", new CookieRuleDefinition(Create.Extension()).Validate(Rule(1, "a", false, false, "None"))?.Code);
            Assert.Equal("InvalidCookieName", new CookieRuleDefinition(Create.Extension()).Validate(Rule(1, "", true, false, ""))?.Code);
        }

        [Theory]
        [InlineData("Lax", "strict", "strict")]
        [InlineData("Lax", "none", "lax")]
        [InlineData("Lax", null, "lax")]
        [InlineData("Strict", "lax", "strict")]
        [InlineData("None", "strict", "none")]
        [InlineData("", "strict", "strict")]
        public async Task A_lax_cookie_rule_does_not_weaken_a_strict_cookie(string rule, string? sent, string expected)
        {
            var stored = new StoredConfiguration([], [], [])
            {
                CookieRules = [new() { Id = Guid.NewGuid(), Enabled = true, NamePattern = "*", Secure = true, SameSite = rule }],
            };

            var response = await SendAsync(stored, "GET", "/", x =>
                x.Response.Headers.Append("Set-Cookie", "a=1; path=/; secure" + (sent is null ? "" : $"; samesite={sent}")));

            Assert.Equal($"a=1; path=/; secure; samesite={expected}", response.Headers.GetValues("Set-Cookie").Single());
        }

        [Fact]
        public void Cookie_rules_do_not_touch_the_session_of_the_backoffice()
        {
            Assert.Null(CookieRule.TryCreate(new() { NamePattern = "*", Secure = true, SameSite = "None" }, out var rule));
            string?[] session = ["UMB_UCONTEXT=1; path=/; samesite=strict", "UMB_UCONTEXTC1=1; path=/; samesite=strict"];

            Assert.Equal(session, CookieRule.Apply([rule!], session, "UMB_UCONTEXT"));
            Assert.Equal("a=1; path=/; secure; samesite=none", CookieRule.Apply([rule!], ["a=1; path=/; samesite=strict"], "UMB_UCONTEXT").Single());
        }

        [Fact]
        public async Task The_backoffice_is_out_of_reach_of_stored_headers_and_restrictions()
        {
            var header = new HeaderRuleModel { Id = Guid.NewGuid(), Enabled = true, HeaderName = "X-Test", Value = "1" };
            var stored = new StoredConfiguration([], [header], []);
            var options = new SecurityMiddlewareOptions
            {
                CspEnabled = true,
                ContentSecurityPolicy = "default-src 'none'",
                MethodRestrictionsEnabled = true,
                AllowedMethods = ["GET"],
                QueryFilteringEnabled = true,
                BlockedQueryPatterns = ["select"],
            };

            var backOffice = await SendAsync(stored, "PUT", "/umbraco/management/api?q=select", options: options);
            Assert.Equal(200, (int)backOffice.StatusCode);
            Assert.Null(Header(backOffice, "Content-Security-Policy"));
            Assert.Null(Header(backOffice, "X-Test"));

            var site = await SendAsync(stored, "GET", "/", options: options);
            Assert.Equal("default-src 'none'", Header(site, "Content-Security-Policy"));
            Assert.Equal("1", Header(site, "X-Test"));

            Assert.Equal(405, (int)(await SendAsync(stored, "PUT", "/umbraco/surface/form", options: options)).StatusCode);

            options.CspIncludesBackOffice = true;
            Assert.NotNull(Header(await SendAsync(stored, "GET", "/umbraco", options: options), "Content-Security-Policy"));
        }

        [Theory]
        [InlineData("X-Test", "Set", "a", "", null)]
        [InlineData("X-Test", "Remove", "", "", null)]
        [InlineData("X-Test", "Set", "", "", "InvalidHeaderValue")]
        [InlineData("X-Test", "Set", "ñ", "", "InvalidHeaderValue")]
        [InlineData("X Test", "Set", "a", "", "InvalidHeaderName")]
        [InlineData("content-length", "Set", "1", "", "ReservedHeader")]
        [InlineData("X-Test", "Other", "a", "", "InvalidAction")]
        [InlineData("X-Test", "Set", "a", "page", "InvalidPattern")]
        [InlineData("X-Test", "Set", "a", "/umbraco/*", "ProtectedPath")]
        [InlineData("X-Test", "Set", "a", "/umbraco/delivery/*", null)]
        public void Header_validation(string name, string mode, string value, string path, string? error)
        {
            var rule = new HeaderRuleModel { HeaderName = name, Mode = mode, Value = value, PathPattern = path };
            var definition = new HeaderRuleDefinition(Create.Extension());
            definition.Normalize(rule);

            Assert.Equal(error, definition.Validate(rule)?.Code);
        }

        [Theory]
        [InlineData("Public", 60, null)]
        [InlineData("Public", null, "InvalidMaxAge")]
        [InlineData("Private", -1, "InvalidMaxAge")]
        [InlineData("NoStore", null, null)]
        [InlineData("1", 60, "InvalidAction")]
        public void Cache_validation(string mode, int? maxAge, string? error)
            => Assert.Equal(error, new CacheRuleDefinition(Create.Extension()).Validate(Cache(1, mode, maxAge: maxAge))?.Code);

        private static string? ValidateSettings(SecurityMiddlewareOptions original, Action<SecurityMiddlewareOptions> change, string ip = "10.0.0.1", bool https = true)
        {
            var values = JsonSerializer.Deserialize<SecurityMiddlewareOptions>(JsonSerializer.Serialize(original))!;
            change(values);
            SettingsDefinition.Normalize(values);

            var changes = SettingsDefinition.GetChanges(original, values);
            var row = new SettingsModel { ModuleAlias = "x", Json = changes.ToJsonString() };
            var snapshot = Create.Factory().Create(original, new([row], [], []));

            return (SettingsDefinition.Validate(values, changes)
                ?? SettingsDefinition.ValidateAccess(snapshot, new(Guid.Empty, IPAddress.Parse(ip), https), changes))?.Code;
        }

        [Fact]
        public void Settings_cannot_lock_out_whoever_saves_them()
        {
            void Allow(SecurityMiddlewareOptions x) { x.IpRestrictionsEnabled = true; x.AllowedIps = ["10.0.0.0/8"]; }

            Assert.Null(ValidateSettings(new(), Allow));
            Assert.Equal("WouldLockYouOut", ValidateSettings(new(), Allow, ip: "11.0.0.1"));
            Assert.Equal("WouldLockYouOut", ValidateSettings(new(), x => { x.IpRestrictionsEnabled = true; x.BlockedIps = ["10.0.0.1"]; }));
            Assert.Null(ValidateSettings(new(), x => x.BlockedIps = ["10.0.0.1"]));
            Assert.Null(ValidateSettings(new(), x => x.EnforceHttps = true));
            Assert.Equal("HttpsRequired", ValidateSettings(new(), x => x.EnforceHttps = true, https: false));
            Assert.Equal("ProtectedPath", ValidateSettings(new(), x => x.BlockedPaths = ["/umbraco/"]));
            Assert.Equal("InvalidBlockedPath", ValidateSettings(new(), x => x.BlockedPaths = ["/"]));
            Assert.Equal("InvalidBodySize", ValidateSettings(new(), x => x.MaxRequestBodySizeBytes = 10));
            Assert.Equal("InvalidHeaderValue", ValidateSettings(new(), x => x.CspEnabled = true));
            Assert.Null(ValidateSettings(new(), x => { x.CspEnabled = true; x.ContentSecurityPolicy = "default-src 'self';\r\n img-src *"; }));
        }

        [Fact]
        public void Only_the_settings_that_change_are_stored_and_validated()
        {
            var original = new SecurityMiddlewareOptions { BlockedPaths = ["/umbraco"], MaxRequestBodySizeBytes = 10, EnforceHttps = true };
            var values = new SecurityMiddlewareOptions
            {
                BlockedPaths = ["/umbraco"], EnforceHttps = true, HstsEnabled = true,
                Enabled = false, SafeMode = true, CspIncludesBackOffice = true, CustomHeaders = { ["a"] = "b" },
            };

            Assert.Equal("""{"HstsEnabled":true,"MaxRequestBodySizeBytes":null}""", SettingsDefinition.GetChanges(original, values).ToJsonString());
            Assert.Null(ValidateSettings(original, x => x.HstsEnabled = true, https: false));
        }
    }
}
