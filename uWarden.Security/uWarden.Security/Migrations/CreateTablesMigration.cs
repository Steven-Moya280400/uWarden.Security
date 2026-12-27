using Umbraco.Cms.Infrastructure.Migrations;
using uWarden.Security.Models;

namespace uWarden.Security.Migrations
{
    public class CreateTablesMigration : MigrationBase
    {
        public CreateTablesMigration(IMigrationContext context) : base(context) { }

        protected override void Migrate()
        {
            CreateTable<SettingsModel>(SettingsModel.TABLENAME);
            CreateTable<RouteRuleModel>(RouteRuleModel.TABLENAME);
            CreateTable<HeaderRuleModel>(HeaderRuleModel.TABLENAME);
            CreateTable<CookieRuleModel>(CookieRuleModel.TABLENAME);
            CreateTable<CorsPolicyModel>(CorsPolicyModel.TABLENAME);
            CreateTable<CspReportModel>(CspReportModel.TABLENAME);
            CreateTable<EventModel>(EventModel.TABLENAME);
            CreateTable<AuditModel>(AuditModel.TABLENAME);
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
