using System.Net;
using System.Text;
using System.Text.Json.Nodes;
using uWarden.Security.Authorization;
using Xunit;

namespace uWarden.Security.IntegrationTests
{
    [Collection(UmbracoCollection.Name)]
    public class ApiAttackTests(UmbracoSite site)
    {
        private static readonly string Long = new('a', 100_000);

        private static readonly string[] Hostile =
        [
            "null", "\"\"", "\" \"", "\"" + Long + "\"", "\"/" + Long + "\"", "0", "-1", "2147483647", "-2147483648", "99999999999999999999", "1.5", "true", "[]", "{}", "[null]", "[[[]]]",
            "\"' OR 1=1 --\"", "\"'; DROP TABLE uWardenSecurityRouteRule; --\"", "\"/a'); DELETE FROM umbracoUser; --\"", "\"@0 @1 {0}\"",
            "\"/x\\r\\nSet-Cookie: a=b\"", "\"\\u0000\"", "\"/\\u0000\"", "\"/%00%0d%0a\"", "\"\\ud800\"", "\"/\\ud83d\\ude00\"", "\"\\u202e\"",
            "\"<script>alert(1)</script>\"", "\"/../../umbraco\"", "\"/*\"", "\"*\"", "\"/%\"", "\"/%zz\"", "\"" + new string('*', 499) + "\"", "\"/" + string.Concat(Enumerable.Repeat("*a", 249)) + "\"",
            "\"javascript:alert(1)\"", "\"//evil.example\"", "\"https://*\"", "[\"*\",\"https://a.test\"]", "[\"" + Long + "\"]", "[\"a,b\\r\\nX: y\"]",
        ];

        public static TheoryData<string> Resources() => new(Endpoints.Resources);

        [Theory]
        [MemberData(nameof(Resources))]
        public async Task No_value_breaks_the_API_or_the_site(string resource)
        {
            var url = UmbracoSite.Api + resource;
            var template = Endpoints.ValidRule(resource, "fuzz");
            var names = template.Select(x => x.Key).Concat(["methods", "headers", "exposedHeaders", "statusCode", "target", "maxAgeSeconds", "contentTypePattern", "version", "id"]).Distinct();
            using var visitor = site.Anonymous();

            foreach (var name in names)
            {
                foreach (var value in Hostile)
                {
                    var rest = string.Concat(template.Where(x => x.Key != name).Select(x => $",\"{x.Key}\":{x.Value?.ToJsonString() ?? "null"}"));
                    var json = $"{{\"{name}\":{value}{rest}}}";
                    var response = await site.Admin.SendAsync("POST", url, new StringContent(json, Encoding.UTF8, "application/json"));
                    var shown = $"{name}={value[..Math.Min(value.Length, 60)]}: {(int)response.StatusCode}";
                    Assert.True((int)response.StatusCode is 201 or 400, shown);

                    if (response.StatusCode != HttpStatusCode.Created)
                        continue;

                    var id = (await response.JsonAsync())["id"];
                    Assert.True((int)(await visitor.GetAsync("/fuzz")).StatusCode < 500 , shown);
                    Assert.True((await site.Admin.SendAsync("GET", url)).IsSuccessStatusCode, shown);
                    Assert.True((await site.Admin.SendAsync("DELETE", $"{url}/{id}")).IsSuccessStatusCode, shown);
                }
            }
        }

        [Theory]
        [InlineData("")]
        [InlineData("null")]
        [InlineData("[]")]
        [InlineData("{")]
        [InlineData("{\"values\":null}")]
        [InlineData("{\"values\":{\"allowedIps\":null,\"blockedIps\":[null],\"removeHeaders\":null,\"allowedMethods\":[null],\"blockedPaths\":[null],\"customHeaders\":null}}")]
        [InlineData("<xml/>")]
        [InlineData("deep")]
        public async Task Malformed_bodies_are_refused(string body)
        {
            if (body == "deep")
                body = string.Concat(Enumerable.Repeat("{\"a\":", 5000)) + "1" + new string('}', 5000);

            foreach (var x in Endpoints.Of(site, Guid.NewGuid()).Where(x => x.Method is "POST" or "PUT"))
            {
                var response = await site.Admin.SendAsync(x.Method, x.Path, new StringContent(body, Encoding.UTF8, "application/json"));
                Assert.True((int)response.StatusCode < 500, $"{x.Method} {x.Path}: {(int)response.StatusCode}");
            }

            await ResetSettingsAsync();
        }

        [Fact]
        public async Task The_search_is_not_a_way_into_the_database()
        {
            var url = UmbracoSite.Api + "route-rules";
            var id = (await (await site.Admin.SendAsync("POST", url, Endpoints.ValidBody(url))).JsonAsync())["id"];

            foreach (var filter in new[] { "' OR '1'='1", "%", "_", "[a-z]", "!", "!%", "' UNION SELECT * FROM umbracoUser --", "'; DROP TABLE uWardenSecurityRouteRule; --", "@0", "\\" })
            {
                var response = await site.Admin.SendAsync("GET", $"{url}?filter={Uri.EscapeDataString(filter)}");
                Assert.True(response.IsSuccessStatusCode, filter);
                Assert.True(0 == (int)(await response.JsonAsync())["total"]!, filter);
            }

            foreach (var page in new[] { "skip=-1&take=-1", "skip=2147483647&take=2147483647", "take=0" })
                Assert.True((await site.Admin.SendAsync("GET", $"{url}?{page}")).IsSuccessStatusCode, page);

            Assert.True((await site.Admin.SendAsync("DELETE", $"{url}/{id}")).IsSuccessStatusCode);
        }

        [Theory]
        [MemberData(nameof(Resources))]
        public async Task The_identity_and_the_version_are_decided_by_the_server(string resource)
        {
            var url = UmbracoSite.Api + resource;
            var body = Endpoints.ValidBody(resource);
            var chosen = Guid.NewGuid();
            body["id"] = chosen;
            body["version"] = 99;
            body["updatedByKey"] = chosen;
            var rule = await (await site.Admin.SendAsync("POST", url, body)).JsonAsync();

            Assert.NotEqual(chosen, (Guid)rule["id"]!);
            Assert.Equal(1, (int)rule["version"]!);

            var other = await (await site.Admin.SendAsync("POST", url, Endpoints.ValidBody(resource))).JsonAsync();
            var forged = Endpoints.ValidBody(resource);
            forged["id"] = other["id"]!.DeepClone();
            forged["version"] = 1;
            Assert.True((await site.Admin.SendAsync("PUT", $"{url}/{rule["id"]}", forged)).IsSuccessStatusCode);
            Assert.Equal(other.ToJsonString(), (await (await site.Admin.SendAsync("GET", $"{url}/{other["id"]}")).JsonAsync()).ToJsonString());

            foreach (var id in new[] { rule["id"], other["id"] })
                await site.Admin.SendAsync("DELETE", $"{url}/{id}");
        }

        [Theory]
        [MemberData(nameof(Resources))]
        public async Task Only_one_of_many_simultaneous_changes_wins(string resource)
        {
            var url = UmbracoSite.Api + resource;
            var rule = await (await site.Admin.SendAsync("POST", url, Endpoints.ValidBody(resource))).JsonAsync();
            var one = $"{url}/{rule["id"]}";

            var results = await Task.WhenAll(Enumerable.Range(0, 25).Select(_ => site.Admin.SendAsync("PUT", one, rule)));

            Assert.Equal(1, results.Count(x => x.StatusCode == HttpStatusCode.OK));
            Assert.Equal(24, results.Count(x => x.StatusCode == HttpStatusCode.Conflict));
            Assert.Equal(2, (int)(await (await site.Admin.SendAsync("GET", one)).JsonAsync())["version"]!);
            await site.Admin.SendAsync("DELETE", one);
        }

        [Theory]
        [InlineData("route-rules")]
        [InlineData("header-rules")]
        [InlineData("cache-rules")]
        [InlineData("cookie-rules")]
        public async Task A_rule_without_order_goes_last_even_after_the_highest_one(string resource)
        {
            var url = UmbracoSite.Api + resource;
            var last = Endpoints.ValidBody(resource);
            last["sortOrder"] = int.MaxValue;
            var highest = await site.Admin.SendAsync("POST", url, last);
            var next = Endpoints.ValidBody(resource);
            next["sortOrder"] = 0;
            var added = await (await site.Admin.SendAsync("POST", url, next)).JsonAsync();

            if (highest.IsSuccessStatusCode)
                await site.Admin.SendAsync("DELETE", $"{url}/{(await highest.JsonAsync())["id"]}");

            await site.Admin.SendAsync("DELETE", $"{url}/{added["id"]}");
            Assert.True((int)added["sortOrder"]! > 0, $"Order {added["sortOrder"]}");
        }

        [Theory]
        [InlineData("removeHeaders", "[\"Set-Cookie\"]")]
        [InlineData("removeHeaders", "[\"Location\"]")]
        [InlineData("removeHeaders", "[\"Content-Type\"]")]
        [InlineData("removeHeaders", "[\"content-length\"]")]
        [InlineData("removeHeaders", "[\"Transfer-Encoding\"]")]
        [InlineData("removeHeaders", "[\"WWW-Authenticate\"]")]
        [InlineData("removeHeaders", "[\"X Y\"]")]
        [InlineData("blockedPaths", "[\"/umbraco\"]")]
        [InlineData("blockedPaths", "[\"/UMBRACO/management\"]")]
        [InlineData("blockedPaths", "[\"//umbraco\"]")]
        [InlineData("blockedPaths", "[\"/%75mbraco\"]")]
        [InlineData("blockedPaths", "[\"/\\\\umbraco\"]")]
        [InlineData("blockedPaths", "[\"/x/../umbraco\"]")]
        [InlineData("blockedPaths", "[\"/\"]")]
        [InlineData("blockedPaths", "[\"/App_Plugins\"]")]
        [InlineData("maxRequestBodySizeBytes", "1")]
        [InlineData("maxRequestBodySizeBytes", "-1")]
        [InlineData("hstsMaxAge", "-1")]
        [InlineData("xFrameOptions", "\"ALLOWALL\"")]
        [InlineData("referrerPolicy", "\"x\"")]
        [InlineData("allowedIps", "[\"0.0.0.0/99\"]")]
        [InlineData("allowedIps", "[\"010.0.0.1\"]")]
        [InlineData("allowedIps", "[\"10.1\"]")]
        [InlineData("allowedIps", "[\"1\"]")]
        [InlineData("blockedIps", "[\"localhost\"]")]
        [InlineData("allowedMethods", "[\"TRACE\"]")]
        [InlineData("contentSecurityPolicy", "\"default-src ñ\"")]
        public async Task Dangerous_settings_are_refused(string name, string value)
        {
            var response = await SaveAsync(x => x[name] = JsonNode.Parse(value));
            var status = response.StatusCode;
            await ResetSettingsAsync();
            Assert.Equal(HttpStatusCode.BadRequest, status);
        }

        [Fact]
        public async Task Nobody_can_lock_themselves_out_or_touch_the_emergency_switches()
        {
            foreach (var change in new Action<JsonObject>[]
            {
                x => { x["ipRestrictionsEnabled"] = true; x["allowedIps"] = new JsonArray("10.9.9.9"); },
                x => { x["ipRestrictionsEnabled"] = true; x["blockedIps"] = new JsonArray("127.0.0.0/8"); },
                x => { x["ipRestrictionsEnabled"] = true; x["blockedIps"] = new JsonArray("0.0.0.0/0"); },
                x => { x["ipRestrictionsEnabled"] = true; x["blockedIps"] = new JsonArray("::ffff:127.0.0.1"); },
            })
            {
                Assert.Equal(HttpStatusCode.BadRequest, (await SaveAsync(change)).StatusCode);
            }

            Assert.Equal(HttpStatusCode.OK, (await SaveAsync(x =>
            {
                x["enabled"] = false;
                x["safeMode"] = true;
                x["cspIncludesBackOffice"] = true;
                x["customHeaders"] = new JsonObject { ["X-Evil"] = "1" };
                x["cspEnabled"] = true;
                x["contentSecurityPolicy"] = "default-src 'none'";
                x["methodRestrictionsEnabled"] = true;
                x["allowedMethods"] = new JsonArray("GET");
                x["queryFilteringEnabled"] = true;
                x["blockedQueryPatterns"] = new JsonArray("a");
            })).StatusCode);

            var saved = (await (await site.Admin.SendAsync("GET", UmbracoSite.Api + "settings")).JsonAsync())["values"]!;
            Assert.True((bool)saved["enabled"]!);
            Assert.False((bool)saved["safeMode"]!);
            Assert.False((bool)saved["cspIncludesBackOffice"]!);
            Assert.Empty(saved["customHeaders"]!.AsObject());

            var user = await site.CreateUserInSectionsAsync(SecuritySection.Alias);
            var backOffice = await user.SendAsync("GET", UmbracoSite.Api + "route-rules?filter=a");
            Assert.Equal(HttpStatusCode.OK, backOffice.StatusCode);
            Assert.False(backOffice.Headers.Contains("Content-Security-Policy"));

            using var visitor = site.Anonymous();
            Assert.Equal(HttpStatusCode.MethodNotAllowed, (await visitor.PostAsync("/x", null)).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest, (await visitor.GetAsync("/x?q=a")).StatusCode);

            await ResetSettingsAsync();
        }

        [Fact]
        public async Task Rules_for_everything_leave_the_backoffice_alone()
        {
            var ids = new List<(string Resource, JsonNode? Id)>();

            foreach (var (resource, change) in new (string, Action<JsonObject>)[]
            {
                ("route-rules", x => x["pattern"] = "*"),
                ("header-rules", x => { x["pathPattern"] = ""; x["headerName"] = "Location"; x["mode"] = "Remove"; }),
                ("header-rules", x => { x["pathPattern"] = "*"; x["headerName"] = "Content-Type"; x["value"] = "text/plain"; }),
                ("cache-rules", x => { x["pathPattern"] = "/*"; x["mode"] = "Public"; x["maxAgeSeconds"] = 31536000; }),
                ("cookie-rules", x => { x["namePattern"] = "*"; x["sameSite"] = "Strict"; }),
            })
            {
                var body = Endpoints.ValidBody(resource);
                change(body);
                var response = await site.Admin.SendAsync("POST", UmbracoSite.Api + resource, body);
                Assert.Equal(HttpStatusCode.Created, response.StatusCode);
                ids.Add((resource, (await response.JsonAsync())["id"]));
            }

            using var visitor = site.Anonymous();
            Assert.Equal(HttpStatusCode.Forbidden, (await visitor.GetAsync("/anything")).StatusCode);

            var user = await site.CreateUserInSectionsAsync(SecuritySection.Alias);
            var answer = await user.SendAsync("GET", UmbracoSite.Api + "settings");
            Assert.Equal(HttpStatusCode.OK, answer.StatusCode);
            Assert.Equal("application/json", answer.Content.Headers.ContentType?.MediaType);
            Assert.DoesNotContain("public", answer.Headers.CacheControl?.ToString() ?? "");

            foreach (var (resource, id) in ids)
                Assert.Equal(HttpStatusCode.NoContent, (await user.SendAsync("DELETE", $"{UmbracoSite.Api}{resource}/{id}")).StatusCode);
        }

        [Fact]
        public async Task Errors_do_not_give_details_of_the_server()
        {
            foreach (var body in new[] { "{", "{\"sortOrder\":\"x\"}", "{\"pattern\":5}" })
            {
                var response = await site.Admin.SendAsync("POST", UmbracoSite.Api + "route-rules", new StringContent(body, Encoding.UTF8, "application/json"));
                var text = await response.Content.ReadAsStringAsync();
                Assert.DoesNotContain("   at ", text);
                Assert.DoesNotContain("SQLite", text);
                Assert.DoesNotContain(":\\", text);
            }
        }

        private async Task<HttpResponseMessage> SaveAsync(Action<JsonObject> change)
        {
            var settings = await (await site.Admin.SendAsync("GET", UmbracoSite.Api + "settings")).JsonAsync();
            change(settings["values"]!.AsObject());
            return await site.Admin.SendAsync("PUT", UmbracoSite.Api + "settings", settings);
        }

        private async Task ResetSettingsAsync()
        {
            var settings = await (await site.Admin.SendAsync("GET", UmbracoSite.Api + "settings")).JsonAsync();
            settings["values"] = System.Text.Json.JsonSerializer.SerializeToNode(new SecurityMiddlewareOptions(), new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web));
            Assert.Equal(HttpStatusCode.OK, (await site.Admin.SendAsync("PUT", UmbracoSite.Api + "settings", settings)).StatusCode);
        }
    }
}
