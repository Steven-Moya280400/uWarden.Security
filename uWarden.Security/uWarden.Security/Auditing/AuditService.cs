using System.Text.Json.Nodes;
using NPoco;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Infrastructure.Scoping;
using uWarden.Security.Models;

namespace uWarden.Security.Auditing
{
    public sealed record AuditChange(string Field, JsonNode? OldValue, JsonNode? NewValue);

    public sealed record AuditEntry(
        Guid Id, string Module, Guid? EntityId, string? Name, string Action, DateTime ChangedUtc, Guid UserKey, string? UserName, IReadOnlyCollection<AuditChange> Changes);

    public interface IAuditService
    {
        Task<(IReadOnlyCollection<AuditEntry> Items, long Total)> GetPagedAsync(int skip, int take);
    }

    internal sealed class AuditService : IAuditService
    {
        private static readonly string[] NameFields = [nameof(RouteRuleModel.Name), nameof(HeaderRuleModel.HeaderName), nameof(CookieRuleModel.NamePattern)];

        private readonly IScopeProvider _scopeProvider;
        private readonly IUserService _userService;

        public AuditService(IScopeProvider scopeProvider, IUserService userService)
        {
            _scopeProvider = scopeProvider;
            _userService = userService;
        }

        public async Task<(IReadOnlyCollection<AuditEntry> Items, long Total)> GetPagedAsync(int skip, int take)
        {
            using var scope = _scopeProvider.CreateScope(autoComplete: true);

            var total = await scope.Database.ExecuteScalarAsync<long>(new Sql($"SELECT COUNT(*) FROM {AuditModel.TABLENAME}"));
            var rows = await scope.Database.SkipTakeAsync<AuditModel>(skip, take, new Sql($"SELECT * FROM {AuditModel.TABLENAME} ORDER BY ChangedUtc DESC, Id"));
            var names = new Dictionary<Guid, string?>();

            foreach (var key in rows.Select(x => x.ChangedByKey).Distinct())
                names[key] = (await _userService.GetAsync(key))?.Name;

            return (rows.Select(x => ToEntry(x, names[x.ChangedByKey])).ToList(), total);
        }

        private static AuditEntry ToEntry(AuditModel row, string? userName)
        {
            var before = Parse(row.OldJson);
            var after = Parse(row.NewJson);
            var name = NameFields.Select(x => (after ?? before)?[x]?.ToString()).FirstOrDefault(x => !string.IsNullOrEmpty(x));

            var changes = (before ?? []).Concat(after ?? []).Select(x => x.Key).Distinct()
                .Select(x => (Name: x, Old: before?[x], New: after?[x]))
                .Where(x => !JsonNode.DeepEquals(x.Old, x.New))
                .Select(x => new AuditChange(System.Text.Json.JsonNamingPolicy.CamelCase.ConvertName(x.Name), x.Old, x.New))
                .ToList();

            return new AuditEntry(row.Id, row.ModuleAlias, row.EntityId, name, row.Action, DateTime.SpecifyKind(row.ChangedUtc, DateTimeKind.Utc), row.ChangedByKey, userName, changes);
        }

        private static JsonObject? Parse(string? json) => json is null ? null : JsonNode.Parse(json)!.AsObject();
    }
}
