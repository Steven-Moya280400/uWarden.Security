using Microsoft.Extensions.Options;
using NPoco;
using Umbraco.Cms.Infrastructure.Scoping;
using uCommons.Core.Auditing;
using uCommons.Core.Caching;
using uCommons.Core.Rules;
using uWarden.Security.Configuration;
using uWarden.Security.Models;

namespace uWarden.Security.Settings
{
    internal sealed class SecuritySettingsService : ISecuritySettingsService
    {
        private const string ModuleAlias = "General";

        private readonly IScopeProvider _scopeProvider;
        private readonly SecuritySnapshotFactory _factory;
        private readonly IOptionsMonitor<SecurityMiddlewareOptions> _options;
        private readonly IExtensionRefresher _refresher;
        private readonly SecurityExtension _extension;
        private readonly TimeProvider _timeProvider;

        public SecuritySettingsService(
            IScopeProvider scopeProvider,
            SecuritySnapshotFactory factory,
            IOptionsMonitor<SecurityMiddlewareOptions> options,
            IExtensionRefresher refresher,
            SecurityExtension extension,
            TimeProvider timeProvider)
        {
            _scopeProvider = scopeProvider;
            _factory = factory;
            _options = options;
            _refresher = refresher;
            _extension = extension;
            _timeProvider = timeProvider;
        }

        public async Task<SecuritySettings> GetAsync()
        {
            using var scope = _scopeProvider.CreateScope(autoComplete: true);
            var rows = await FetchAsync(scope.Database);

            return new SecuritySettings(
                _factory.MergeSettings(_options.CurrentValue, rows),
                rows.FirstOrDefault(x => x.ModuleAlias == ModuleAlias)?.Version ?? 0);
        }

        public async Task<SettingsResult> SaveAsync(SecurityMiddlewareOptions values, int version, SettingsCaller caller)
        {
            SettingsDefinition.Normalize(values);
            SecuritySettings saved;

            using (var scope = _scopeProvider.CreateScope())
            {
                scope.EagerWriteLock(_extension.LockId);
                var rows = await FetchAsync(scope.Database);
                var row = rows.FirstOrDefault(x => x.ModuleAlias == ModuleAlias);

                if ((row?.Version ?? 0) != version)
                    return new SettingsResult(null, RuleError.Conflict);

                var original = _factory.MergeSettings(_options.CurrentValue, rows.Where(x => x != row));
                var changes = SettingsDefinition.GetChanges(original, values);

                if (SettingsDefinition.Validate(values, changes) is { } error)
                    return new SettingsResult(null, error);

                var updated = new SettingsModel
                {
                    Id = row?.Id ?? Guid.NewGuid(),
                    ModuleAlias = ModuleAlias,
                    Json = changes.ToJsonString(),
                    Version = version + 1,
                    UpdatedUtc = _timeProvider.GetUtcNow().UtcDateTime,
                    UpdatedByKey = caller.UserKey,
                };

                var snapshot = _factory.Create(original, new StoredConfiguration([updated], [], []));

                if (SettingsDefinition.ValidateAccess(snapshot, caller, changes) is { } accessError)
                    return new SettingsResult(null, accessError);

                if (row is null)
                {
                    await scope.Database.InsertAsync(updated);
                }
                else
                {
                    var affected = await scope.Database.ExecuteAsync(new Sql(
                        $"UPDATE {SettingsModel.TABLENAME} SET Json = @0, Version = @1, UpdatedUtc = @2, UpdatedByKey = @3 WHERE Id = @4 AND Version = @5",
                        updated.Json, updated.Version, updated.UpdatedUtc, updated.UpdatedByKey, updated.Id, version));

                    if (affected == 0)
                        return new SettingsResult(null, RuleError.Conflict);
                }

                await AuditLog.AddAsync(
                    scope.Database, _extension, ModuleAlias, updated.Id, _factory.MergeSettings(_options.CurrentValue, rows), snapshot.Options,
                    caller.UserKey, updated.UpdatedUtc, onlyDifferences: true);

                saved = new SecuritySettings(snapshot.Options, updated.Version);
                scope.Complete();
            }

            _refresher.RefreshAllServers(_extension);
            return new SettingsResult(saved);
        }

        private static Task<List<SettingsModel>> FetchAsync(IDatabaseQuery database)
            => database.FetchAsync<SettingsModel>($"SELECT * FROM {SettingsModel.TABLENAME}");
    }
}
