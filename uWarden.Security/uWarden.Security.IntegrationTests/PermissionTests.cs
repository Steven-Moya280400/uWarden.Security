using System.Net;
using System.Net.Http.Headers;
using System.Reflection;
using System.Text;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Umbraco.Cms.Web.Common.Routing;
using Umbraco.Cms.Web.Website.Controllers;
using uCommons.Core.Authorization;
using uCommons.Core.Controllers;
using uWarden.Security.Authorization;
using uWarden.Security.Controllers;
using Xunit;

namespace uWarden.Security.IntegrationTests
{
    [Collection(UmbracoCollection.Name)]
    public class PermissionTests(UmbracoSite site)
    {
        private const string Section = SecuritySection.Alias;

        private static readonly string[] UmbracoSections =
        [
            "Umb.Section.Content", "Umb.Section.Media", "Umb.Section.Settings", "Umb.Section.Packages",
            "Umb.Section.Users", "Umb.Section.Members", "Umb.Section.Translation",
        ];

        [Fact]
        public void No_controller_is_public()
        {
            var controllers = typeof(AuditController).Assembly.GetTypes()
                .Where(x => x is { IsAbstract: false } && (typeof(ControllerBase).IsAssignableFrom(x) || x.Name.EndsWith("Controller"))).ToList();

            Assert.NotEmpty(controllers);
            Assert.All(controllers, x =>
            {
                Assert.True(typeof(ExtensionControllerBase).IsAssignableFrom(x), $"{x.Name} does not inherit the permissions");
                Assert.False(typeof(SurfaceController).IsAssignableFrom(x), $"{x.Name} is a surface controller");
                Assert.Equal(Section, x.GetCustomAttribute<ExtensionSectionAttribute>()?.Alias);
                Assert.NotNull(x.GetCustomAttribute<BackOfficeRouteAttribute>());
                Assert.DoesNotContain(x.GetMembers().Append(x), m => m.GetCustomAttributes(true).OfType<IAllowAnonymous>().Any());
            });
        }

        [Fact]
        public void Every_endpoint_asks_for_the_section()
        {
            var endpoints = Endpoints.Of(site, Guid.NewGuid());

            Assert.True(endpoints.Count >= 27, $"Only {endpoints.Count} endpoints");
            Assert.All(endpoints, x =>
            {
                Assert.StartsWith(UmbracoSite.Api, x.Path);
                Assert.Null(x.Endpoint.Metadata.GetMetadata<IAllowAnonymous>());
                Assert.Contains(x.Endpoint.Metadata.GetOrderedMetadata<IAuthorizeData>(), y => y.Policy == ExtensionSectionAttribute.Policy);
                Assert.Equal(Section, x.Endpoint.Metadata.GetMetadata<ExtensionSectionAttribute>()?.Alias);
            });
        }

        private async Task AssertAllAsync(HttpStatusCode expected, Func<string, string, object?, Task<HttpResponseMessage>> send)
        {
            var created = await (await site.Admin.SendAsync("POST", UmbracoSite.Api + "route-rules", Endpoints.ValidBody("route-rules"))).JsonAsync();
            var id = (Guid)created["id"]!;
            var before = await Endpoints.StateAsync(site);

            foreach (var x in Endpoints.Of(site, id))
            {
                var response = await send(x.Method, x.Path, x.Method is "POST" or "PUT" ? Endpoints.ValidBody(x.Path) : null);
                var body = await response.Content.ReadAsStringAsync();
                Assert.True(expected == response.StatusCode, $"{x.Method} {x.Path}: {(int)response.StatusCode} instead of {(int)expected}");
                Assert.DoesNotContain("sortOrder", body);
            }

            Assert.Equal(before, await Endpoints.StateAsync(site));
            await site.Admin.SendAsync("DELETE", $"{UmbracoSite.Api}route-rules/{id}");
        }

        [Fact]
        public async Task Anonymous_visitors_cannot_do_anything()
        {
            using var client = site.Anonymous();
            await AssertAllAsync(HttpStatusCode.Unauthorized, (method, path, body) => client.SendAsync(
                new HttpRequestMessage(new HttpMethod(method), path) { Content = body is null ? null : System.Net.Http.Json.JsonContent.Create(body) }));
        }

        [Theory]
        [InlineData("Editors")]
        [InlineData("Writers")]
        [InlineData("Translators")]
        [InlineData("Sensitive data")]
        public async Task The_other_roles_of_Umbraco_cannot_do_anything(string group)
        {
            var user = await site.CreateUserAsync(await site.FindGroupAsync(group));
            await AssertAllAsync(HttpStatusCode.Forbidden, (method, path, body) => user.SendAsync(method, path, body));
        }

        [Fact]
        public async Task All_the_other_sections_together_are_not_enough()
        {
            var user = await site.CreateUserInSectionsAsync(UmbracoSections);
            await AssertAllAsync(HttpStatusCode.Forbidden, (method, path, body) => user.SendAsync(method, path, body));
        }

        [Theory]
        [InlineData("Section.Security")]
        [InlineData("uWarden.Section.Security2")]
        [InlineData("uWarden.Section")]
        [InlineData("*")]
        public async Task A_similar_section_is_not_enough(string section)
        {
            var user = await site.CreateUserInSectionsAsync(section);
            Assert.Equal(HttpStatusCode.Forbidden, (await user.SendAsync("GET", UmbracoSite.Api + "settings")).StatusCode);
        }

        public static TheoryData<string> Resources() => new(Endpoints.Resources);

        [Theory]
        [MemberData(nameof(Resources))]
        public async Task Administrators_can_do_everything(string resource) => await AssertFullAccessAsync(site.Admin, resource);

        [Fact]
        public async Task An_editor_who_is_given_the_section_can_do_everything_until_it_is_taken_away()
        {
            var editors = await site.FindGroupAsync("Editors");
            var original = await site.GetSectionsAsync(editors);
            var user = await site.CreateUserAsync(editors);
            Assert.Equal(HttpStatusCode.Forbidden, (await user.SendAsync("GET", UmbracoSite.Api + "settings")).StatusCode);

            try
            {
                await site.SetSectionsAsync(editors, [.. original, Section]);

                foreach (var resource in Endpoints.Resources)
                    await AssertFullAccessAsync(user, resource);

                var settings = await (await user.SendAsync("GET", UmbracoSite.Api + "settings")).JsonAsync();
                Assert.Equal(HttpStatusCode.OK, (await user.SendAsync("PUT", UmbracoSite.Api + "settings", settings)).StatusCode);

                Assert.Equal(HttpStatusCode.Forbidden, (await user.SendAsync("GET", UmbracoSite.Management + "user-group")).StatusCode);
            }
            finally
            {
                await site.SetSectionsAsync(editors, original);
            }

            await AssertAllAsync(HttpStatusCode.Forbidden, (method, path, body) => user.SendAsync(method, path, body));
        }

        private static async Task AssertFullAccessAsync(BackOfficeUser user, string resource)
        {
            var url = UmbracoSite.Api + resource;
            var created = await user.SendAsync("POST", url, Endpoints.ValidBody(resource));
            Assert.Equal(HttpStatusCode.Created, created.StatusCode);

            var rule = await created.JsonAsync();
            var one = $"{url}/{rule["id"]}";
            Assert.Equal(HttpStatusCode.OK, (await user.SendAsync("GET", url)).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await user.SendAsync("GET", one)).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await user.SendAsync("PUT", one, rule)).StatusCode);
            Assert.Equal(HttpStatusCode.NoContent, (await user.SendAsync("DELETE", one)).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await user.SendAsync("GET", one)).StatusCode);
        }

        [Fact]
        public async Task The_backoffice_shows_the_section_only_to_those_who_have_it()
        {
            static async Task<bool> SeesAsync(BackOfficeUser user)
                => (await (await user.SendAsync("GET", UmbracoSite.Management + "user/current")).JsonAsync())["allowedSections"]!.AsArray().Any(x => (string?)x == Section);

            Assert.True(await SeesAsync(site.Admin));
            Assert.True(await SeesAsync(await site.CreateUserInSectionsAsync(Section)));
            Assert.False(await SeesAsync(await site.CreateUserInSectionsAsync(UmbracoSections)));

            var group = await site.CreateGroupAsync("Umb.Section.Content");
            var user = await site.CreateUserAsync(group);
            await site.SetSectionsAsync(group, "Umb.Section.Content", Section);
            Assert.True(await SeesAsync(await site.SignInAsync(user.Email)));
        }

        [Fact]
        public async Task Users_who_leave_the_group_or_are_disabled_lose_access_at_once()
        {
            var group = await site.CreateGroupAsync(Section);
            var other = await site.CreateGroupAsync("Umb.Section.Content");
            var moved = await site.CreateUserAsync(group);
            var disabled = await site.CreateUserAsync(group);

            foreach (var user in new[] { moved, disabled })
                Assert.Equal(HttpStatusCode.OK, (await user.SendAsync("GET", UmbracoSite.Api + "settings")).StatusCode);

            Assert.True((await site.Admin.SendAsync("POST", UmbracoSite.Management + "user/set-user-groups", new { userIds = new[] { new { id = moved.Id } }, userGroupIds = new[] { new { id = other } } })).IsSuccessStatusCode);
            Assert.True((await site.Admin.SendAsync("POST", UmbracoSite.Management + "user/disable", new { userIds = new[] { new { id = disabled.Id } } })).IsSuccessStatusCode);

            foreach (var user in new[] { moved, disabled })
            {
                Assert.Contains((await user.SendAsync("GET", UmbracoSite.Api + "settings")).StatusCode, new[] { HttpStatusCode.Forbidden, HttpStatusCode.Unauthorized });
                Assert.Contains((await user.SendAsync("POST", UmbracoSite.Api + "route-rules", Endpoints.ValidBody("route-rules"))).StatusCode, new[] { HttpStatusCode.Forbidden, HttpStatusCode.Unauthorized });
            }
        }

        [Fact]
        public async Task Signing_out_ends_the_access()
        {
            var user = await site.CreateUserInSectionsAsync(Section);
            Assert.Equal(HttpStatusCode.OK, (await user.SendAsync("GET", UmbracoSite.Api + "settings")).StatusCode);

            await user.SendAsync("GET", UmbracoSite.Management + "security/back-office/signout");
            Assert.Equal(HttpStatusCode.Unauthorized, (await user.SendAsync("GET", UmbracoSite.Api + "settings")).StatusCode);
        }

        [Fact]
        public async Task Forged_credentials_are_refused()
        {
            static string Part(string json) => Convert.ToBase64String(Encoding.UTF8.GetBytes(json)).TrimEnd('=').Replace('+', '-').Replace('/', '_');
            var claims = Part($$"""{"sub":"-1","role":"admin","iss":"{{site.Address}}/","exp":4102444800,"scope":"offline_access"}""");
            var session = site.Admin.SessionCookies.Select(x => x.Split(';')[0]).OrderByDescending(x => x.Length).First();
            var name = session.Split('=', 2)[0];
            var token = session.Split('=', 2)[1];
            using var client = site.Anonymous();

            foreach (var value in new[]
            {
                "Bearer", "Bearer ", "Bearer null", "Bearer undefined", "Bearer [redacted]", "Bearer ' OR 1=1 --", "Bearer " + new string('a', 6000),
                $"Bearer {Part("""{"alg":"none","typ":"at+jwt"}""")}.{claims}.",
                $"Bearer {Part("""{"alg":"HS256","typ":"at+jwt"}""")}.{claims}.{Part("x")}",
                "Bearer " + token[..^1], "Bearer " + token + "A", "Bearer " + new string(token.Reverse().ToArray()),
                "Bearer " + (token[0] == 'A' ? 'B' : 'A') + token[1..], token, "Basic " + token,
                "Basic " + Convert.ToBase64String(Encoding.UTF8.GetBytes("admin@example.test:admin")),
            })
            {
                var request = new HttpRequestMessage(HttpMethod.Get, UmbracoSite.Api + "settings");
                request.Headers.TryAddWithoutValidation("Authorization", value);
                Assert.True(HttpStatusCode.Unauthorized == (await client.SendAsync(request)).StatusCode, value);
            }

            foreach (var value in new[]
            {
                "", "null", "admin", claims, new string('a', 3000), "chunks-2", token[..^5], token[..(token.Length / 2)],
                new string(token.Reverse().ToArray()), (token[0] == 'A' ? 'B' : 'A') + token[1..],
            })
            {
                var request = new HttpRequestMessage(HttpMethod.Get, UmbracoSite.Api + "settings");
                request.Headers.TryAddWithoutValidation("Cookie", $"{name}={value}");
                Assert.True(HttpStatusCode.Unauthorized == (await client.SendAsync(request)).StatusCode, value);
            }
        }

        [Fact]
        public async Task Another_site_cannot_use_the_session_of_an_administrator()
        {
            // Browsers do not send a SameSite=Strict cookie with the requests of other sites.
            var name = site.Services.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>().Get(Umbraco.Cms.Core.Constants.Security.BackOfficeAuthenticationType).Cookie.Name!;
            Assert.Contains(site.Admin.SessionCookies, x => x.StartsWith(name, StringComparison.Ordinal));
            Assert.All(site.Admin.SessionCookies, x =>
            {
                Assert.Contains("samesite=strict", x, StringComparison.OrdinalIgnoreCase);
                Assert.Contains("httponly", x, StringComparison.OrdinalIgnoreCase);
                Assert.Contains("secure", x, StringComparison.OrdinalIgnoreCase);
            });

            // A subdomain does send it, but only with the content types that need no preflight, and those are refused.
            var before = await Endpoints.StateAsync(site);

            foreach (var type in new[] { "text/plain", "application/x-www-form-urlencoded", "multipart/form-data" })
            {
                HttpContent content = new StringContent(Endpoints.ValidBody("route-rules").ToJsonString());

                if (type == "multipart/form-data")
                    content = new MultipartFormDataContent { { content, "rule" } };
                else
                    content.Headers.ContentType = MediaTypeHeaderValue.Parse(type);

                Assert.Equal(HttpStatusCode.UnsupportedMediaType, (await site.Admin.SendAsync("POST", UmbracoSite.Api + "route-rules", content)).StatusCode);
            }

            Assert.Equal(before, await Endpoints.StateAsync(site));
        }

        [Fact]
        public async Task A_policy_for_any_origin_does_not_open_the_backoffice()
        {
            var policy = Endpoints.ValidBody("cors-policies");
            policy["origins"] = new JsonArray("*");
            policy["pathPattern"] = "";
            var id = (await (await site.Admin.SendAsync("POST", UmbracoSite.Api + "cors-policies", policy)).JsonAsync())["id"];

            try
            {
                using var client = site.Anonymous();

                async Task<HttpResponseMessage> PreflightAsync(string path)
                {
                    var request = new HttpRequestMessage(HttpMethod.Options, site.Address + path);
                    request.Headers.Add("Origin", "https://evil.example");
                    request.Headers.Add("Access-Control-Request-Method", "PUT");
                    request.Headers.Add("Access-Control-Request-Headers", "content-type");
                    return await client.SendAsync(request);
                }

                Assert.True((await PreflightAsync("/any")).Headers.Contains("Access-Control-Allow-Origin"));

                foreach (var path in new[] { UmbracoSite.Api + "settings", UmbracoSite.Management + "user", "/UMBRACO/x", "//umbraco/uwarden-security/api/v1/settings", "/umbraco%5Cx", "/App_Plugins/x" })
                    Assert.False((await PreflightAsync(path)).Headers.Contains("Access-Control-Allow-Origin"), path);

                var response = await site.Admin.SendAsync("GET", UmbracoSite.Api + "settings", change: x => x.Headers.Add("Origin", "https://evil.example"));
                Assert.False(response.Headers.Contains("Access-Control-Allow-Origin"));
            }
            finally
            {
                await site.Admin.SendAsync("DELETE", $"{UmbracoSite.Api}cors-policies/{id}");
            }
        }

        [Fact]
        public async Task There_is_no_other_way_in()
        {
            var editor = await site.CreateUserAsync(await site.FindGroupAsync("Editors"));
            using var client = site.Anonymous();
            const string api = "/umbraco/uwarden-security/api/v1/settings";

            foreach (var path in new[]
            {
                "/umbraco/surface/SecuritySettings/Get", "/umbraco/surface/RouteRules/GetAll", "/umbraco/api/SecuritySettings/Get",
                "/umbraco/api/RouteRules/GetAll", "/umbraco/uWarden/SecuritySettings/Get", "/SecuritySettings/Get", "/RouteRules/GetAll", "/uwarden-security/api/v1/settings",
                "/umbraco/backoffice/uwarden-security/api/v1/settings", "/umbraco/backoffice/api/RouteRules/GetAll",
                api.ToUpperInvariant(), api + "/", api + "/.", "/" + api, api + ";x=1", api + "%20", api + "%00", api + ".json", "/x/.." + api, api.Replace("/umbraco/", "/umbraco//"),
                api.Replace("/umbraco/", "/umbraco/%2e/"), api.Replace("settings", "%73ettings"), "/umbraco%2Fuwarden-security/api/v1/settings", "/" + api.Replace('/', '\\'), "/umbraco%5Cuwarden-security%5Capi%5Cv1%5Csettings",
            })
            {
                foreach (var send in new Func<Task<HttpResponseMessage>>[] { () => client.GetAsync(site.Address + path), () => editor.SendAsync("GET", site.Address + path) })
                {
                    var body = await (await send()).Content.ReadAsStringAsync();
                    Assert.False(body.Contains("allowedIps", StringComparison.OrdinalIgnoreCase) || body.Contains("sortOrder", StringComparison.OrdinalIgnoreCase), path);
                }
            }

            foreach (var (name, value) in new[]
            {
                ("X-HTTP-Method-Override", "GET"), ("X-Original-URL", api), ("X-Rewrite-URL", api), ("X-Forwarded-For", "127.0.0.1"), ("X-Forwarded-User", "admin"),
                ("X-Real-IP", "127.0.0.1"), ("Forwarded", "for=127.0.0.1"), ("X-Forwarded-Prefix", "/umbraco"), ("Referer", site.Address + "/umbraco"), ("X-Requested-With", "XMLHttpRequest"),
            })
            {
                var response = await editor.SendAsync("GET", api, change: x => x.Headers.TryAddWithoutValidation(name, value));
                Assert.True(response.StatusCode == HttpStatusCode.Forbidden, name);
                Assert.Equal(HttpStatusCode.Forbidden, (await editor.SendAsync("PUT", api, Endpoints.ValidBody(api), change: x => x.Headers.TryAddWithoutValidation(name, value))).StatusCode);
            }
        }
    }
}
