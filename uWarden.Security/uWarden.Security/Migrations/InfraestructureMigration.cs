using Umbraco.Cms.Infrastructure.Migrations;
using uWarden.Security.Models;

namespace uWarden.Security.Migrations
{
    public class InfraestructureMigration : MigrationBase
    {
        public InfraestructureMigration(IMigrationContext context) : base(context) { }

        protected override void Migrate()
        {
            if (!TableExists("uWardenSecurityRouteRule"))
            {
                Create.Table<RouteRuleModel>().Do();
            }

            if (!TableExists("uWardenSecuritySecuritySettings"))
            {
                Create.Table<SettingsModel>().Do();
            }
        }
    }
}
