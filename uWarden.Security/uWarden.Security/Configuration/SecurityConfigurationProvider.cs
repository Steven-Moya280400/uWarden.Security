using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace uWarden.Security.Configuration
{
    internal sealed class SecurityConfigurationProvider : IDisposable
    {
        private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(30);

        private readonly ISecurityConfigurationStore _store;
        private readonly SecuritySnapshotFactory _factory;
        private readonly IOptionsMonitor<SecurityMiddlewareOptions> _options;
        private readonly ILogger<SecurityConfigurationProvider> _logger;
        private readonly TimeProvider _timeProvider;
        private readonly SemaphoreSlim _loadLock = new(1, 1);
        private readonly IDisposable? _optionsSubscription;

        private volatile CacheEntry? _current;
        private StoredConfiguration? _lastStored;
        private int _version;

        public SecurityConfigurationProvider(
            ISecurityConfigurationStore store,
            SecuritySnapshotFactory factory,
            IOptionsMonitor<SecurityMiddlewareOptions> options,
            ILogger<SecurityConfigurationProvider> logger,
            TimeProvider timeProvider)
        {
            _store = store;
            _factory = factory;
            _options = options;
            _logger = logger;
            _timeProvider = timeProvider;
            _optionsSubscription = options.OnChange(_ => Invalidate());
        }

        public void Invalidate() => Interlocked.Increment(ref _version);

        public ValueTask<SecuritySnapshot> GetAsync()
        {
            var current = _current;
            return current is not null && IsFresh(current) ? new(current.Snapshot) : new(LoadAsync());
        }

        public void Dispose()
        {
            _optionsSubscription?.Dispose();
            _loadLock.Dispose();
        }

        private bool IsFresh(CacheEntry entry)
            => entry.Version == Volatile.Read(ref _version)
                && (entry.ExpiresAt is null || _timeProvider.GetUtcNow() < entry.ExpiresAt);

        private async Task<SecuritySnapshot> LoadAsync()
        {
            await _loadLock.WaitAsync();

            try
            {
                if (_current is { } current && IsFresh(current))
                    return current.Snapshot;

                var version = Volatile.Read(ref _version);
                var options = _options.CurrentValue;
                DateTimeOffset? expiresAt = null;
                var stored = StoredConfiguration.Empty;

                if (options.SafeMode)
                {
                    _logger.LogWarning("uWarden.Security is in safe mode: the rules stored in the database are not applied.");
                }
                else if (options.Enabled)
                {
                    if (!_store.IsAvailable)
                        return _factory.Create(options, _lastStored ?? stored);

                    try
                    {
                        stored = _lastStored = await _store.LoadAsync();
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "The security rules could not be read. The last known ones stay in use until the next attempt.");
                        stored = _lastStored ?? stored;
                        expiresAt = _timeProvider.GetUtcNow() + RetryDelay;
                    }
                }

                var snapshot = _factory.Create(options, stored);
                _current = new CacheEntry(snapshot, version, expiresAt);
                return snapshot;
            }
            finally
            {
                _loadLock.Release();
            }
        }

        private sealed record CacheEntry(SecuritySnapshot Snapshot, int Version, DateTimeOffset? ExpiresAt);
    }
}
