using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using uWarden.Security.Configuration;

namespace uWarden.Security.Tests
{
    internal sealed class FakeStore : ISecurityConfigurationStore
    {
        public bool IsAvailable { get; set; } = true;
        public StoredConfiguration Stored { get; set; } = StoredConfiguration.Empty;
        public Exception? Failure { get; set; }
        public Func<Task>? OnLoad { get; set; }
        public int Loads;

        public async Task<StoredConfiguration> LoadAsync()
        {
            Interlocked.Increment(ref Loads);
            var stored = Stored;
            if (OnLoad is not null) await OnLoad();
            return Failure is null ? stored : throw Failure;
        }
    }

    internal sealed class FakeOptions(SecurityMiddlewareOptions value) : IOptionsMonitor<SecurityMiddlewareOptions>
    {
        private Action<SecurityMiddlewareOptions, string?>? _listener;

        public SecurityMiddlewareOptions CurrentValue { get; private set; } = value;
        public SecurityMiddlewareOptions Get(string? name) => CurrentValue;
        public IDisposable? OnChange(Action<SecurityMiddlewareOptions, string?> listener)
        {
            _listener += listener;
            return null;
        }

        public void Change(SecurityMiddlewareOptions value)
        {
            CurrentValue = value;
            _listener?.Invoke(value, null);
        }
    }

    internal sealed class FakeTime : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = DateTimeOffset.UnixEpoch;
        public override DateTimeOffset GetUtcNow() => Now;
    }

    internal static class Create
    {
        public static SecuritySnapshotFactory Factory() => new(NullLogger<SecuritySnapshotFactory>.Instance);

        public static SecurityConfigurationProvider Provider(FakeStore store, FakeOptions? options = null, TimeProvider? time = null)
            => new(store, Factory(), options ?? new FakeOptions(new()), NullLogger<SecurityConfigurationProvider>.Instance, time ?? TimeProvider.System);

        public static SecurityExtension Extension() => new(Provider(new FakeStore()));
    }
}
