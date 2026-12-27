using Umbraco.Cms.Core;
using Umbraco.Cms.Infrastructure.Migrations;
using uWarden.Security.Authorization;

namespace uWarden.Security.Migrations
{
    public class GrantSectionToAdministratorsMigration : AsyncMigrationBase
    {
        public GrantSectionToAdministratorsMigration(IMigrationContext context) : base(context) { }

        protected override Task MigrateAsync()
            => Database.ExecuteAsync(
                $"INSERT INTO {Constants.DatabaseSchema.Tables.UserGroup2App} (userGroupId, app) "
                + $"SELECT g.id, @0 FROM {Constants.DatabaseSchema.Tables.UserGroup} g WHERE g.userGroupAlias = @1 "
                + $"AND NOT EXISTS (SELECT 1 FROM {Constants.DatabaseSchema.Tables.UserGroup2App} a WHERE a.userGroupId = g.id AND a.app = @0)",
                [SecuritySection.Alias, Constants.Security.AdminGroupAlias]);
    }
}
