using System.Net;
using uWarden.Security.Configuration;
using uWarden.Security.Models;
using Xunit;

namespace uWarden.Security.Tests
{
    public class SecuritySnapshotFactoryTests
    {
        private static SecuritySnapshot FromSettings(SecurityMiddlewareOptions options, params string[] json)
            => Create.Factory().Create(options, new(
                json.Select((x, i) => new SettingsModel { ModuleAlias = $"m{i}", Json = x }).ToList(), [], []));

        [Fact]
        public void Stored_settings_override_only_the_values_they_contain()
        {
            var options = new SecurityMiddlewareOptions { XFrameOptions = "DENY", BlockedPaths = ["/old"], MaxRequestBodySizeBytes = 5 };

            var result = FromSettings(options,
                """{"blockedPaths":["/new"],"unknown":1}""",
                """{"HstsEnabled":true,"MaxRequestBodySizeBytes":null,"RemoveHeaders":null}""").Options;

            Assert.Equal(["/new"], result.BlockedPaths);
            Assert.True(result.HstsEnabled);
            Assert.Null(result.MaxRequestBodySizeBytes);
            Assert.Equal(["X-Powered-By"], result.RemoveHeaders);
            Assert.Equal("DENY", result.XFrameOptions);
            Assert.Equal(["/old"], options.BlockedPaths);
        }

        [Fact]
        public void Stored_settings_cannot_change_the_emergency_switches()
        {
            var result = FromSettings(new(), """{"Enabled":false,"safeMode":true}""").Options;

            Assert.True(result.Enabled);
            Assert.False(result.SafeMode);
        }

        [Theory]
        [InlineData("not json")]
        [InlineData("[]")]
        [InlineData("null")]
        [InlineData("""{"HstsMaxAge":"abc"}""")]
        [InlineData("""{"HstsMaxAge":1,"HSTSMAXAGE":2,"HstsMaxAge":3,"BlockedPaths":7}""")]
        public void An_invalid_settings_row_does_not_affect_the_others(string json)
        {
            var result = FromSettings(new(), json, """{"XFrameOptions":"DENY"}""").Options;

            Assert.Equal("DENY", result.XFrameOptions);
            Assert.Equal(31536000, result.HstsMaxAge);
        }

        [Fact]
        public void A_stored_rule_that_is_too_complex_does_not_break_the_site()
        {
            var pattern = "/" + new string('*', 300);
            var id = Guid.NewGuid();
            var snapshot = Create.Factory().Create(new(), new([],
                [new() { Id = id, Enabled = true, HeaderName = "X-Test", Value = "1", PathPattern = pattern }, new() { Id = id, Enabled = true, HeaderName = "X-Test", Value = "1", ContentTypePattern = pattern }],
                [new() { Id = id, Enabled = true, Pattern = pattern }])
            {
                CacheRules = [new() { Id = id, Enabled = true, Mode = "NoStore", PathPattern = pattern }, new() { Id = id, Enabled = true, Mode = "NoStore", ContentTypePattern = pattern }],
                CorsPolicies = [new() { Id = id, Enabled = true, Origins = "*", PathPattern = pattern }],
                CookieRules = [new() { Id = id, Enabled = true, NamePattern = pattern }],
            });

            Assert.DoesNotContain(snapshot.Headers, x => x.Name == "X-Test");
            Assert.Equal(0, snapshot.RouteRules.Count);
            Assert.Empty(snapshot.CacheRules);
            Assert.Empty(snapshot.CorsRules);
            Assert.Empty(snapshot.CookieRules);
        }

        [Fact]
        public void Skips_entries_that_would_break_every_request()
        {
            var snapshot = Create.Factory().Create(
                new()
                {
                    BlockedPaths = ["no-slash", "/", ""],
                    CustomHeaders = { ["Bad Name"] = "x", ["X-Bad"] = "a\r\nb", ["X-Good"] = "a" },
                },
                new([], [new HeaderRuleModel { Enabled = true, HeaderName = "X-Mode", Mode = "7" }], []));

            Assert.Equal(["/no-slash"], snapshot.BlockedPaths.Select(x => x.Value));
            Assert.Contains(snapshot.Headers, x => x.Name == "X-Good");
            Assert.DoesNotContain(snapshot.Headers, x => x.Name is "Bad Name" or "X-Bad" or "X-Mode");
        }

        [Theory]
        [InlineData("10.0.0.0/8", "10.200.1.1", true)]
        [InlineData("10.0.0.0/8", "11.0.0.1", false)]
        [InlineData("10.0.0.7/30", "10.0.0.5", true)]
        [InlineData("192.168.1.5", "::ffff:192.168.1.5", true)]
        [InlineData("2001:db8::/33", "2001:db8:7fff::1", true)]
        [InlineData("2001:db8::/33", "2001:db8:8000::1", false)]
        [InlineData("0.0.0.0/0", "::1", false)]
        [InlineData("10.0.0.0/33", "10.0.0.0", false)]
        [InlineData("garbage", "10.0.0.0", false)]
        public void Allow_list_matches_addresses_and_ranges(string rule, string address, bool allowed)
        {
            var snapshot = Create.Factory().Create(new() { AllowedIps = [rule] }, StoredConfiguration.Empty);

            Assert.Equal(allowed, snapshot.IsIpAllowed(IPAddress.Parse(address)));
        }

        [Theory]
        [InlineData("/private/*", "/PRIVATE/a/b", true)]
        [InlineData("/private/*", "/private", false)]
        [InlineData("*.bak", "/x/site.bak", true)]
        [InlineData("/a.b", "/axb", false)]
        [InlineData("/a", "/a\n", false)]
        public void Wildcards(string pattern, string value, bool matches)
            => Assert.Equal(matches, new WildcardPattern(pattern).IsMatch(value));
    }
}
