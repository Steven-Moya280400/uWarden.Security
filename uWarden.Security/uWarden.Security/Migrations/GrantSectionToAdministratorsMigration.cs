using Umbraco.Cms.Infrastructure.Migrations;
using uCommons.Core.Migrations;
using uWarden.Security.Authorization;

namespace uWarden.Security.Migrations
{
    public class GrantSectionToAdministratorsMigration : ExtensionMigrationBase
    {
        public GrantSectionToAdministratorsMigration(IMigrationContext context) : base(context) { }

        protected override Task MigrateAsync() => GrantSectionToAdministratorsAsync(SecuritySection.Alias);
    }
}
