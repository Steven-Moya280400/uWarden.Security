using Microsoft.AspNetCore.Http;
using uWarden.Security.Models;
using uWarden.Security.Routing;
using Xunit;
using static uWarden.Security.Routing.RouteRuleOperationStatus;

namespace uWarden.Security.Tests
{
    public class RouteRuleTests
    {
        private static RouteRuleModel Redirect(string pattern, string target, int order = 1, string? methods = null)
            => new() { Id = Guid.NewGuid(), Name = "r", Enabled = true, Action = "Redirect", Pattern = pattern, Target = target, SortOrder = order, Methods = methods };

        private static RouteRuleModel Block(string pattern, int order = 1)
            => new() { Id = Guid.NewGuid(), Name = "b", Enabled = true, Pattern = pattern, SortOrder = order };

        private static string? Location(RouteRuleModel model, string path, string query = "", string pathBase = "")
        {
            Assert.Equal(Success, RouteRule.TryCreate(model, out var rule));
            return new RouteRuleSet([rule!]).Match("GET", path) is { } match
                ? match.Rule.Target!.Build(match.Captures, pathBase, new QueryString(query))
                : null;
        }

        [Theory]
        [InlineData("/a", "/b", "/A/", "", "/b")]
        [InlineData("/a", "/b", "/ab", "", null)]
        [InlineData("/", "/home", "/", "", "/home")]
        [InlineData("/old/*", "/new/*", "/old/x/y", "?p=1", "/new/x/y?p=1")]
        [InlineData("/*/p/*", "/q/*?c=*", "/a/p/b", "?z=1", "/q/a?c=b&z=1")]
        [InlineData("/a", "/b?x=1#top", "/a", "?y=2", "/b?x=1&y=2#top")]
        [InlineData("/old/*", "https://example.com/*", "/old/x", "", "https://example.com/x")]
        [InlineData("/old/*", "/año nuevo/*", "/old/ñ b", "", "/a%C3%B1o%20nuevo/%C3%B1%20b")]
        [InlineData("/a", "/ya%20codificado", "/a", "", "/ya%20codificado")]
        public void Builds_the_location(string pattern, string target, string path, string query, string? expected)
            => Assert.Equal(expected, Location(Redirect(pattern, target), path, query));

        [Theory]
        [InlineData("/old//evil.com", "/evil.com")]
        [InlineData("/old/\\evil.com", "/evil.com")]
        [InlineData("/old/x\r\nSet-Cookie: a", "/x%0D%0ASet-Cookie%3A%20a")]
        [InlineData("/old/x?to=1#f", "/x%3Fto%3D1%23f")]
        public void A_visitor_cannot_choose_the_destination(string path, string expected)
            => Assert.Equal(expected, Location(Redirect("/old/*", "/*"), path));

        [Fact]
        public void Local_targets_respect_the_virtual_directory()
            => Assert.Equal("/site/b", Location(Redirect("/a", "/b"), "/a", pathBase: "/site"));

        [Fact]
        public void The_first_matching_rule_wins_whatever_its_kind()
        {
            RouteRule Compile(RouteRuleModel model)
            {
                RouteRule.TryCreate(model, out var rule);
                return rule!;
            }

            var set = new RouteRuleSet(new[]
            {
                Redirect("/a/exact", "/1", methods: "POST"), Redirect("/a/*", "/2"), Redirect("/a/exact", "/3"), Redirect("/b", "/4"), Redirect("/*", "/5"),
            }.Select(Compile));

            string Target(string method, string path)
            {
                var match = set.Match(method, path)!.Value;
                return match.Rule.Target!.Build(match.Captures, "", default);
            }

            Assert.Equal("/1", Target("POST", "/a/exact"));
            Assert.Equal("/2", Target("GET", "/a/exact"));
            Assert.Equal("/4", Target("GET", "/b"));
            Assert.Equal("/5", Target("GET", "/c"));
            Assert.Null(set.Match("GET", "/umbraco/login"));
            Assert.Null(set.Match("GET", "/app_plugins/x.js"));
            Assert.NotNull(set.Match("GET", "/umbraco-news"));
        }

        [Theory]
        [InlineData("a", "/b", InvalidPattern)]
        [InlineData("", "/b", InvalidPattern)]
        [InlineData("https://site.com/a", "/b", InvalidPattern)]
        [InlineData("/a?x=1", "/b", InvalidPattern)]
        [InlineData("/umbraco", "/b", ProtectedPath)]
        [InlineData("/Umbraco/login*", "/b", ProtectedPath)]
        [InlineData("/umbraco-news", "/b", Success)]
        [InlineData("/a", "", InvalidTarget)]
        [InlineData("/a", "b", InvalidTarget)]
        [InlineData("/a", "//evil.com", InvalidTarget)]
        [InlineData("/a", "/\\evil.com", InvalidTarget)]
        [InlineData("/a", "javascript:alert(1)", InvalidTarget)]
        [InlineData("/a", "/b/*", InvalidTarget)]
        [InlineData("/*", "https://*", InvalidTarget)]
        [InlineData("/*", "https://site.com*", InvalidTarget)]
        [InlineData("/*", "https://*.site.com/", InvalidTarget)]
        [InlineData("/*", "https://site.com/*", Success)]
        [InlineData("/a", "/a/", Success)]
        [InlineData("/*", "/new/*", RedirectLoop)]
        [InlineData("/About", "/about", Success)]
        [InlineData("/old/*", "/new/*", Success)]
        public void Validates_rules(string pattern, string target, RouteRuleOperationStatus expected)
            => Assert.Equal(expected, RouteRuleValidator.Validate(Redirect(pattern, target), []));

        [Fact]
        public void Detects_loops_between_active_rules()
        {
            var back = Redirect("/b", "/a", order: 5);

            Assert.Equal(RedirectLoop, RouteRuleValidator.Validate(Redirect("/a", "/b"), [back]));
            Assert.Equal(Success, RouteRuleValidator.Validate(Redirect("/a", "/b"), [Block("/b"), back]));

            back.Enabled = false;
            Assert.Equal(Success, RouteRuleValidator.Validate(Redirect("/a", "/b"), [back]));
        }

        [Fact]
        public void Validates_the_other_fields()
        {
            RouteRuleOperationStatus With(Action<RouteRuleModel> change)
            {
                var rule = Redirect("/a", "/b");
                change(rule);
                return RouteRuleValidator.Validate(rule, []);
            }

            Assert.Equal(InvalidName, With(x => x.Name = " "));
            Assert.Equal(InvalidAction, With(x => x.Action = "Other"));
            Assert.Equal(InvalidStatusCode, With(x => x.StatusCode = 403));
            Assert.Equal(InvalidStatusCode, With(x => { x.Action = "Block"; x.StatusCode = 200; }));
            Assert.Equal(InvalidMethods, With(x => x.Methods = "GET,FOO"));
            Assert.Equal(Success, With(x => { x.StatusCode = 308; x.Methods = "get, POST"; }));
        }
    }
}
