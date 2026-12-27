using System.Text.Json;
using System.Text.Json.Nodes;
using NPoco;
using uWarden.Security.Models;
using uWarden.Security.Models.Entities;

namespace uWarden.Security.Auditing
{
    internal static class AuditLog
    {
        private static readonly string[] NotRecorded =
            [nameof(SecurityEntity.Id), nameof(IVersionedEntity.Version), nameof(SecurityUpdatedEntity.UpdatedUtc), nameof(SecurityUpdatedEntity.UpdatedByKey)];

        public static async Task AddAsync(
            IDatabase database, string module, Guid entityId, object? before, object? after, Guid userKey, DateTime utcNow, bool onlyDifferences = false)
        {
            var oldValues = ToJson(before);
            var newValues = ToJson(after);

            if (oldValues is not null && newValues is not null)
            {
                var same = oldValues.Where(x => JsonNode.DeepEquals(x.Value, newValues[x.Key])).Select(x => x.Key).ToList();

                if (same.Count == oldValues.Count)
                    return;

                if (onlyDifferences)
                {
                    foreach (var name in same)
                    {
                        oldValues.Remove(name);
                        newValues.Remove(name);
                    }
                }
            }

            await database.InsertAsync(new AuditModel
            {
                Id = Guid.NewGuid(),
                ModuleAlias = module,
                EntityId = entityId,
                Action = before is null ? AuditActions.Create : after is null ? AuditActions.Delete : AuditActions.Update,
                ChangedUtc = utcNow,
                ChangedByKey = userKey,
                OldJson = oldValues?.ToJsonString(),
                NewJson = newValues?.ToJsonString(),
            });
        }

        private static JsonObject? ToJson(object? value)
        {
            if (value is null)
                return null;

            var json = JsonSerializer.SerializeToNode(value, value.GetType())!.AsObject();

            foreach (var name in NotRecorded)
                json.Remove(name);

            return json;
        }
    }
}
