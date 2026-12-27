using Umbraco.Cms.Core;
using Umbraco.Cms.Infrastructure.Migrations;

namespace uWarden.Security.Migrations
{
    public class AddLockMigration : AsyncMigrationBase
    {
        public AddLockMigration(IMigrationContext context) : base(context) { }

        internal const int LockId = -829501;

        protected override async Task MigrateAsync()
        {
            const string table = Constants.DatabaseSchema.Tables.Lock;

            if (await Database.ExecuteScalarAsync<int>($"SELECT COUNT(*) FROM {table} WHERE id = @0", [LockId]) == 0)
                await Database.ExecuteAsync($"INSERT INTO {table} (id, value, name) VALUES (@0, 1, @1)", [LockId, "uWardenSecurity"]);
        }
    }
}
