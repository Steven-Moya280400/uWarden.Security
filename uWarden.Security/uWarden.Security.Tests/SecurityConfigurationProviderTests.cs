using uWarden.Security.Configuration;
using uWarden.Security.Models;
using Xunit;

namespace uWarden.Security.Tests
{
    public class SecurityConfigurationProviderTests
    {
        private static StoredConfiguration Blocking(string pattern)
            => new([], [], [new RouteRuleModel { Id = Guid.NewGuid(), Enabled = true, Pattern = pattern }]);

        [Fact]
        public async Task Reads_the_store_once_until_invalidated()
        {
            var store = new FakeStore();
            var provider = Create.Provider(store);

            await Task.WhenAll(Enumerable.Range(0, 50).Select(_ => Task.Run(async () => await provider.GetAsync())));
            Assert.Equal(1, store.Loads);

            store.Stored = Blocking("/a");
            Assert.Equal(0, (await provider.GetAsync()).RouteRules.Count);

            provider.Invalidate();
            Assert.Equal(1, (await provider.GetAsync()).RouteRules.Count);
            Assert.Equal(2, store.Loads);
        }

        [Fact]
        public async Task An_invalidation_during_a_load_is_not_lost()
        {
            var store = new FakeStore();
            var provider = Create.Provider(store);
            store.OnLoad = () =>
            {
                store.OnLoad = null;
                store.Stored = Blocking("/a");
                provider.Invalidate();
                return Task.CompletedTask;
            };

            Assert.Equal(0, (await provider.GetAsync()).RouteRules.Count);
            Assert.Equal(1, (await provider.GetAsync()).RouteRules.Count);
        }

        [Fact]
        public async Task Keeps_the_last_rules_when_the_store_fails_and_retries_later()
        {
            var store = new FakeStore { Stored = Blocking("/a") };
            var time = new FakeTime();
            var provider = Create.Provider(store, time: time);
            await provider.GetAsync();

            store.Failure = new InvalidOperationException();
            provider.Invalidate();
            Assert.Equal(1, (await provider.GetAsync()).RouteRules.Count);
            await provider.GetAsync();
            Assert.Equal(2, store.Loads);

            store.Failure = null;
            store.Stored = StoredConfiguration.Empty;
            time.Now += TimeSpan.FromMinutes(1);
            Assert.Equal(0, (await provider.GetAsync()).RouteRules.Count);
        }

        [Fact]
        public async Task Does_not_cache_while_the_store_is_unavailable()
        {
            var store = new FakeStore { IsAvailable = false, Stored = Blocking("/a") };
            var provider = Create.Provider(store);

            Assert.Equal(0, (await provider.GetAsync()).RouteRules.Count);
            Assert.Equal(0, store.Loads);

            store.IsAvailable = true;
            Assert.Equal(1, (await provider.GetAsync()).RouteRules.Count);
        }

        [Fact]
        public async Task Safe_mode_ignores_the_store_and_applies_without_restart()
        {
            var store = new FakeStore { Stored = Blocking("/a") };
            var options = new FakeOptions(new());
            var provider = Create.Provider(store, options);
            Assert.Equal(1, (await provider.GetAsync()).RouteRules.Count);

            options.Change(new() { SafeMode = true, BlockedPaths = ["/b"] });

            var snapshot = await provider.GetAsync();
            Assert.Equal(0, snapshot.RouteRules.Count);
            Assert.Single(snapshot.BlockedPaths);
            Assert.Equal(1, store.Loads);
        }
    }
}
