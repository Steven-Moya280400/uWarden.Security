using Umbraco.Cms.Core.Packaging;
using uWarden.Security.Migrations;

namespace uWarden.Security.MigrationPlans
{
    public class UmbracoSecurityMigrationPlan : PackageMigrationPlan
    {
        public UmbracoSecurityMigrationPlan() : base("Umbraco.Security", "Umbraco.Security")
        { }

        protected override void DefinePlan()
        {
            To<InfraestructureMigration>(Guid.Parse("a011bfa1-9460-4b04-afa5-9b60268b916f"));
        }
    }
}
