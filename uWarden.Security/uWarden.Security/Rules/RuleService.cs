using NPoco;
using Umbraco.Cms.Infrastructure.Scoping;
using uWarden.Security.Auditing;
using uWarden.Security.Configuration;
using uWarden.Security.Migrations;
using uWarden.Security.Models.Entities;

namespace uWarden.Security.Rules
{
    internal sealed class RuleService<TModel> : IRuleService<TModel>
        where TModel : SecurityUpdatedEntity, IVersionedEntity
    {
        private readonly IRuleDefinition<TModel> _definition;
        private readonly IScopeProvider _scopeProvider;
        private readonly ISecurityConfigurationRefresher _refresher;
        private readonly TimeProvider _timeProvider;

        public RuleService(
            IRuleDefinition<TModel> definition,
            IScopeProvider scopeProvider,
            ISecurityConfigurationRefresher refresher,
            TimeProvider timeProvider)
        {
            _definition = definition;
            _scopeProvider = scopeProvider;
            _refresher = refresher;
            _timeProvider = timeProvider;
        }

        private string SelectAll => $"SELECT * FROM {_definition.TableName}";

        public async Task<IReadOnlyCollection<TModel>> GetAllAsync()
        {
            using var scope = _scopeProvider.CreateScope(autoComplete: true);
            return _definition.Sort(await scope.Database.FetchAsync<TModel>(SelectAll)).ToList();
        }

        public async Task<TModel?> GetAsync(Guid id)
        {
            using var scope = _scopeProvider.CreateScope(autoComplete: true);
            return await scope.Database.SingleOrDefaultByIdAsync<TModel>(id);
        }

        public async Task<RuleResult<TModel>> CreateAsync(TModel rule, Guid userKey)
        {
            if (Prepare(rule, userKey) is { } error)
                return error;

            using (var scope = _scopeProvider.CreateScope())
            {
                scope.EagerWriteLock(AddLockMigration.LockId);
                rule.Id = Guid.NewGuid();
                rule.Version = 1;
                await PlaceAsync(scope.Database, rule);
                await scope.Database.InsertAsync(rule);
                await AuditLog.AddAsync(scope.Database, _definition.ModuleAlias, rule.Id, null, rule, userKey, rule.UpdatedUtc);
                scope.Complete();
            }

            _refresher.RefreshAllServers();
            return rule;
        }

        public async Task<RuleResult<TModel>> UpdateAsync(TModel rule, Guid userKey)
        {
            if (Prepare(rule, userKey) is { } error)
                return error;

            using (var scope = _scopeProvider.CreateScope())
            {
                scope.EagerWriteLock(AddLockMigration.LockId);
                if (await scope.Database.SingleOrDefaultByIdAsync<TModel>(rule.Id) is not { } previous)
                    return RuleError.NotFound;

                var claimed = await scope.Database.ExecuteAsync(new Sql(
                    $"UPDATE {_definition.TableName} SET Version = Version + 1 WHERE Id = @0 AND Version = @1", rule.Id, rule.Version));

                if (claimed == 0)
                    return RuleError.Conflict;

                rule.Version++;
                await PlaceAsync(scope.Database, rule);
                await scope.Database.UpdateAsync(rule);
                await AuditLog.AddAsync(scope.Database, _definition.ModuleAlias, rule.Id, previous, rule, userKey, rule.UpdatedUtc);
                scope.Complete();
            }

            _refresher.RefreshAllServers();
            return rule;
        }

        public async Task<RuleError?> DeleteAsync(Guid id, Guid userKey)
        {
            using (var scope = _scopeProvider.CreateScope())
            {
                scope.EagerWriteLock(AddLockMigration.LockId);
                if (await scope.Database.SingleOrDefaultByIdAsync<TModel>(id) is not { } previous)
                    return RuleError.NotFound;

                await scope.Database.ExecuteAsync(new Sql($"DELETE FROM {_definition.TableName} WHERE Id = @0", id));
                await AuditLog.AddAsync(scope.Database, _definition.ModuleAlias, id, previous, null, userKey, _timeProvider.GetUtcNow().UtcDateTime);
                scope.Complete();
            }

            _refresher.RefreshAllServers();
            return null;
        }

        private RuleError? Prepare(TModel rule, Guid userKey)
        {
            _definition.Normalize(rule);
            rule.UpdatedUtc = _timeProvider.GetUtcNow().UtcDateTime;
            rule.UpdatedByKey = userKey;
            return _definition.Validate(rule);
        }

        private async Task PlaceAsync(IDatabaseQuery database, TModel rule)
        {
            if (rule is not ISortedEntity { SortOrder: <= 0 } sorted)
                return;

            var others = await database.FetchAsync<TModel>(SelectAll);
            sorted.SortOrder = SortOrders.Next(others.Where(x => x.Id != rule.Id).OfType<ISortedEntity>().Select(x => x.SortOrder));
        }
    }
}
