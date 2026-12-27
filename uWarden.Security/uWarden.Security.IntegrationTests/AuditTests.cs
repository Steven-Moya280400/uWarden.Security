using System.Net;
using System.Text.Json.Nodes;
using uWarden.Security.Authorization;
using Xunit;

namespace uWarden.Security.IntegrationTests
{
    [Collection(UmbracoCollection.Name)]
    public class AuditTests(UmbracoSite site)
    {
        private const string Url = UmbracoSite.Api + "audit";

        private async Task<(int Total, JsonArray Items)> ReadAsync()
        {
            var page = await (await site.Admin.SendAsync("GET", Url + "?take=100")).JsonAsync();
            return ((int)page["total"]!, page["items"]!.AsArray());
        }

        private static JsonNode Change(JsonNode entry, string field) => entry["changes"]!.AsArray().Single(x => (string)x!["field"]! == field)!;

        [Theory]
        [InlineData("route-rules", "Routes", "name")]
        [InlineData("header-rules", "Headers", "headerName")]
        [InlineData("cache-rules", "Cache", "name")]
        [InlineData("cors-policies", "Cors", "name")]
        [InlineData("cookie-rules", "Cookies", "namePattern")]
        public async Task Says_who_created_changed_and_deleted_a_rule(string resource, string module, string nameField)
        {
            var url = UmbracoSite.Api + resource;
            var user = await site.CreateUserInSectionsAsync(SecuritySection.Alias);
            var before = (await ReadAsync()).Total;

            var rule = await (await user.SendAsync("POST", url, Endpoints.ValidBody(resource))).JsonAsync();
            rule["enabled"] = false;
            Assert.Equal(HttpStatusCode.OK, (await site.Admin.SendAsync("PUT", $"{url}/{rule["id"]}", rule)).StatusCode);
            Assert.Equal(HttpStatusCode.NoContent, (await user.SendAsync("DELETE", $"{url}/{rule["id"]}")).StatusCode);

            var (total, items) = await ReadAsync();
            Assert.Equal(before + 3, total);
            var entries = items.Where(x => (string?)x!["entityId"] == (string?)rule["id"]).Select(x => x!).ToList();

            Assert.Equal(["Delete", "Update", "Create"], entries.Select(x => (string)x["action"]!));
            Assert.Equal([user.Id, entries[1]["userKey"]!.GetValue<Guid>(), user.Id], entries.Select(x => (Guid)x["userKey"]!));
            Assert.Equal(["Test user", "Admin", "Test user"], entries.Select(x => (string)x["userName"]!));
            Assert.All(entries, x =>
            {
                Assert.Equal(module, (string)x["module"]!);
                Assert.Equal((string)rule[nameField]!, (string)x["name"]!);
                Assert.EndsWith("Z", (string)x["changedUtc"]!);
                Assert.True(DateTime.UtcNow - x["changedUtc"]!.GetValue<DateTime>() < TimeSpan.FromMinutes(5));
            });

            var change = Assert.Single(entries[1]["changes"]!.AsArray())!;
            Assert.Equal("enabled", (string)change["field"]!);
            Assert.True((bool)change["oldValue"]!);
            Assert.False((bool)change["newValue"]!);

            Assert.Equal((string)rule[nameField]!, (string)Change(entries[0], nameField)["oldValue"]!);
            Assert.Null(Change(entries[0], nameField)["newValue"]);
        }

        [Fact]
        public async Task Says_which_settings_were_changed()
        {
            async Task SaveAsync(bool value)
            {
                var settings = await (await site.Admin.SendAsync("GET", UmbracoSite.Api + "settings")).JsonAsync();
                settings["values"]!["hstsEnabled"] = value;
                Assert.Equal(HttpStatusCode.OK, (await site.Admin.SendAsync("PUT", UmbracoSite.Api + "settings", settings)).StatusCode);
            }

            var before = (await ReadAsync()).Total;
            await SaveAsync(true);
            await SaveAsync(true);
            await SaveAsync(false);
            var (total, items) = await ReadAsync();

            Assert.Equal(before + 2, total);

            foreach (var (entry, value) in new[] { (items[0]!, false), (items[1]!, true) })
            {
                Assert.Equal("General", (string)entry["module"]!);
                Assert.Equal("Update", (string)entry["action"]!);
                Assert.Single(entry["changes"]!.AsArray());
                Assert.Equal(value, (bool)Change(entry, "hstsEnabled")["newValue"]!);
                Assert.Equal(!value, (bool)Change(entry, "hstsEnabled")["oldValue"]!);
            }
        }

        [Fact]
        public async Task What_is_refused_leaves_no_trace_and_simultaneous_changes_leave_one()
        {
            var url = UmbracoSite.Api + "route-rules";
            var editor = await site.CreateUserInSectionsAsync("Umb.Section.Content");
            var rule = await (await site.Admin.SendAsync("POST", url, Endpoints.ValidBody(url))).JsonAsync();
            var one = $"{url}/{rule["id"]}";
            var before = (await ReadAsync()).Total;

            var invalid = Endpoints.ValidBody(url);
            invalid["pattern"] = "/umbraco";
            Assert.Equal(HttpStatusCode.BadRequest, (await site.Admin.SendAsync("POST", url, invalid)).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await editor.SendAsync("DELETE", one)).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await site.Admin.SendAsync("DELETE", $"{url}/{Guid.NewGuid()}")).StatusCode);
            Assert.Equal(before, (await ReadAsync()).Total);

            rule["enabled"] = false;
            await Task.WhenAll(Enumerable.Range(0, 15).Select(_ => site.Admin.SendAsync("PUT", one, rule)));
            Assert.Equal(before + 1, (await ReadAsync()).Total);

            await Task.WhenAll(Enumerable.Range(0, 10).Select(_ => site.Admin.SendAsync("DELETE", one)));
            Assert.Equal(before + 2, (await ReadAsync()).Total);
        }

        [Fact]
        public async Task Nobody_can_erase_or_rewrite_the_history()
        {
            Assert.Equal(["GET"], Endpoints.Of(site, Guid.NewGuid()).Where(x => x.Path.Contains("/audit")).Select(x => x.Method));

            await (await site.Admin.SendAsync("POST", UmbracoSite.Api + "cookie-rules", Endpoints.ValidBody("cookie-rules"))).JsonAsync();
            var (total, items) = await ReadAsync();

            foreach (var method in new[] { "POST", "PUT", "PATCH", "DELETE" })
            {
                foreach (var path in new[] { Url, $"{Url}/{items[0]!["id"]}" })
                    Assert.False((await site.Admin.SendAsync(method, path, new JsonObject())).IsSuccessStatusCode, $"{method} {path}");
            }

            foreach (var page in new[] { "skip=-1&take=-1", "skip=2147483647&take=2147483647", "take=0" })
                Assert.True((await site.Admin.SendAsync("GET", $"{Url}?{page}")).IsSuccessStatusCode, page);

            Assert.Equal(total, (await ReadAsync()).Total);
        }
    }
}
