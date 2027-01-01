using Umbraco.Cms.Infrastructure.Migrations;
using uCommons.Core.Migrations;
using uWarden.Security.Models;

namespace uWarden.Security.Migrations
{
    public class CreateTablesMigration : ExtensionMigrationBase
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
            CreateAuditTable(SecurityExtension.AuditTable);

            return Task.CompletedTask;
        }
    }
}
