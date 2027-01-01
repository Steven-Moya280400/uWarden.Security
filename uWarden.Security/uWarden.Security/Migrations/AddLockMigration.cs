using Umbraco.Cms.Infrastructure.Migrations;
using uCommons.Core.Migrations;

namespace uWarden.Security.Migrations
{
    public class AddLockMigration : ExtensionMigrationBase
    {
        public AddLockMigration(IMigrationContext context) : base(context) { }

        protected override Task MigrateAsync() => AddLockAsync(SecurityExtension.Lock, "uWardenSecurity");
    }
}
