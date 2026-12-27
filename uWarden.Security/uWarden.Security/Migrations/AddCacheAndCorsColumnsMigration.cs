using Umbraco.Cms.Infrastructure.Migrations;
using Umbraco.Cms.Infrastructure.Persistence.DatabaseAnnotations;
using uWarden.Security.Models;

namespace uWarden.Security.Migrations
{
    public class AddCacheAndCorsColumnsMigration : MigrationBase
    {
        public AddCacheAndCorsColumnsMigration(IMigrationContext context) : base(context) { }

        protected override void Migrate()
        {
            if (!TableExists(CacheRuleModel.TABLENAME))
                Create.Table<CacheRuleModel>().Do();

            if (!ColumnExists(CorsPolicyModel.TABLENAME, nameof(CorsPolicyModel.PathPattern)))
                Alter.Table(CorsPolicyModel.TABLENAME).AddColumn(nameof(CorsPolicyModel.PathPattern)).AsString(500).Nullable().Do();

            if (!ColumnExists(CorsPolicyModel.TABLENAME, nameof(CorsPolicyModel.ExposedHeaders)))
                Alter.Table(CorsPolicyModel.TABLENAME).AddColumn(nameof(CorsPolicyModel.ExposedHeaders))
                    .AsCustom(SqlSyntax.GetSpecialDbType(SpecialDbType.NVARCHARMAX)).Nullable().Do();
        }
    }
}
