using Umbraco.Cms.Infrastructure.Migrations;
using uWarden.Security.Models;

namespace uWarden.Security.Migrations
{
    public class CreateTablesMigration : AsyncMigrationBase
    {
        public CreateTablesMigration(IMigrationContext context) : base(context) { }

        protected override Task MigrateAsync()
        {
            CreateTable<SettingsModel>(SettingsModel.TABLENAME);
            CreateTable<RouteRuleModel>(RouteRuleModel.TABLENAME);
            CreateTable<HeaderRuleModel>(HeaderRuleModel.TABLENAME);
            CreateTable<CookieRuleModel>(CookieRuleModel.TABLENAME);
            CreateTable<CorsPolicyModel>(CorsPolicyModel.TABLENAME);
            CreateTable<CspReportModel>(CspReportModel.TABLENAME);
            CreateTable<EventModel>(EventModel.TABLENAME);
            CreateTable<AuditModel>(AuditModel.TABLENAME);

            return Task.CompletedTask;
        }

        private void CreateTable<TModel>(string tableName)
        {
            if (!TableExists(tableName))
            {
                Create.Table<TModel>().Do();
            }
        }
    }
}
