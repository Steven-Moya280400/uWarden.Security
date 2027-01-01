using NPoco;
using Umbraco.Cms.Infrastructure.Scoping;
using uCommons.Core.Auditing;
using uCommons.Core.Caching;
using uCommons.Core.Rules;
using uWarden.Security.Models;

namespace uWarden.Security.Routing
{
    internal sealed class RouteRuleService : IRouteRuleService
    {
        private const string ModuleAlias = "Routes";
        private const string SelectAll = $"SELECT * FROM {RouteRuleModel.TABLENAME}";

        private readonly IScopeProvider _scopeProvider;
        private readonly IExtensionRefresher _refresher;
        private readonly SecurityExtension _extension;
        private readonly TimeProvider _timeProvider;

        public RouteRuleService(
            IScopeProvider scopeProvider,
            IExtensionRefresher refresher,
            SecurityExtension extension,
            TimeProvider timeProvider)
        {
            _scopeProvider = scopeProvider;
            _refresher = refresher;
            _extension = extension;
            _timeProvider = timeProvider;
        }

        public async Task<(IReadOnlyCollection<RouteRuleModel> Items, long Total)> GetPagedAsync(int skip, int take, string? filter = null)
        {
            using var scope = _scopeProvider.CreateScope(autoComplete: true);

            var where = string.Empty;
            object[] args = [];

            if (!string.IsNullOrWhiteSpace(filter))
            {
                var escaped = filter.Trim().Replace("!", "!!").Replace("%", "!%").Replace("_", "!_").Replace("[", "![");
                where = " WHERE Name LIKE @0 ESCAPE '!' OR Pattern LIKE @0 ESCAPE '!' OR Target LIKE @0 ESCAPE '!'";
                args = [$"%{escaped}%"];
            }

            var total = await scope.Database.ExecuteScalarAsync<long>(new Sql($"SELECT COUNT(*) FROM {RouteRuleModel.TABLENAME}{where}", args));
            var items = await scope.Database.SkipTakeAsync<RouteRuleModel>(skip, take, new Sql($"{SelectAll}{where} ORDER BY SortOrder, Id", args));

            return (items, total);
        }

        public async Task<RouteRuleModel?> GetAsync(Guid id)
        {
            using var scope = _scopeProvider.CreateScope(autoComplete: true);
            return await scope.Database.SingleOrDefaultByIdAsync<RouteRuleModel>(id);
        }

        public async Task<RouteRuleResult> CreateAsync(RouteRuleModel rule, Guid userKey)
        {
            using (var scope = _scopeProvider.CreateScope())
            {
                scope.EagerWriteLock(_extension.LockId);
                var stored = await scope.Database.FetchAsync<RouteRuleModel>(SelectAll);

                rule.Id = Guid.NewGuid();
                rule.Version = 1;

                if (rule.SortOrder <= 0)
                    rule.SortOrder = SortOrders.Next(stored.Select(x => x.SortOrder));

                Prepare(rule, userKey);

                var status = RouteRuleValidator.Validate(rule, stored);

                if (status != RouteRuleOperationStatus.Success)
                    return new RouteRuleResult(status);

                await scope.Database.InsertAsync(rule);
                await AuditLog.AddAsync(scope.Database, _extension, ModuleAlias, rule.Id, null, rule, userKey, rule.UpdatedUtc);
                scope.Complete();
            }

            _refresher.RefreshAllServers(_extension);
            return new RouteRuleResult(RouteRuleOperationStatus.Success, rule);
        }

        public async Task<RouteRuleResult> UpdateAsync(RouteRuleModel rule, Guid userKey)
        {
            using (var scope = _scopeProvider.CreateScope())
            {
                scope.EagerWriteLock(_extension.LockId);
                var stored = await scope.Database.FetchAsync<RouteRuleModel>(SelectAll);

                if (stored.FirstOrDefault(x => x.Id == rule.Id) is not { } previous)
                    return new RouteRuleResult(RouteRuleOperationStatus.NotFound);

                Prepare(rule, userKey);

                var status = RouteRuleValidator.Validate(rule, stored.Where(x => x.Id != rule.Id));

                if (status != RouteRuleOperationStatus.Success)
                    return new RouteRuleResult(status);

                var updated = await scope.Database.ExecuteAsync(new Sql(
                    $"UPDATE {RouteRuleModel.TABLENAME} SET SortOrder = @0, Name = @1, Enabled = @2, Pattern = @3, Methods = @4, "
                    + "Action = @5, Target = @6, StatusCode = @7, UpdatedUtc = @8, UpdatedByKey = @9, Version = @10 "
                    + "WHERE Id = @11 AND Version = @12",
                    rule.SortOrder, rule.Name, rule.Enabled, rule.Pattern, rule.Methods!,
                    rule.Action, rule.Target!, rule.StatusCode!, rule.UpdatedUtc, rule.UpdatedByKey, rule.Version + 1,
                    rule.Id, rule.Version));

                if (updated == 0)
                    return new RouteRuleResult(RouteRuleOperationStatus.Conflict);

                rule.Version++;
                await AuditLog.AddAsync(scope.Database, _extension, ModuleAlias, rule.Id, previous, rule, userKey, rule.UpdatedUtc);
                scope.Complete();
            }

            _refresher.RefreshAllServers(_extension);
            return new RouteRuleResult(RouteRuleOperationStatus.Success, rule);
        }

        public async Task<RouteRuleOperationStatus> DeleteAsync(Guid id, Guid userKey)
        {
            using (var scope = _scopeProvider.CreateScope())
            {
                scope.EagerWriteLock(_extension.LockId);
                if (await scope.Database.SingleOrDefaultByIdAsync<RouteRuleModel>(id) is not { } previous)
                    return RouteRuleOperationStatus.NotFound;

                await scope.Database.ExecuteAsync(new Sql($"DELETE FROM {RouteRuleModel.TABLENAME} WHERE Id = @0", id));
                await AuditLog.AddAsync(scope.Database, _extension, ModuleAlias, id, previous, null, userKey, _timeProvider.GetUtcNow().UtcDateTime);
                scope.Complete();
            }

            _refresher.RefreshAllServers(_extension);
            return RouteRuleOperationStatus.Success;
        }

        private void Prepare(RouteRuleModel rule, Guid userKey)
        {
            rule.Name = (rule.Name ?? string.Empty).Trim();
            rule.Pattern = (rule.Pattern ?? string.Empty).Trim();

            if (rule.Pattern.Contains('%'))
                rule.Pattern = Uri.UnescapeDataString(rule.Pattern);

            var methods = RouteRule.SplitMethods(rule.Methods);
            rule.Methods = methods.Length == 0 ? null : string.Join(',', methods);

            var isRedirect = string.Equals(rule.Action, RouteRuleActions.Redirect, StringComparison.OrdinalIgnoreCase);
            rule.Target = isRedirect ? rule.Target?.Trim() : null;

            rule.UpdatedUtc = _timeProvider.GetUtcNow().UtcDateTime;
            rule.UpdatedByKey = userKey;
        }
    }
}
