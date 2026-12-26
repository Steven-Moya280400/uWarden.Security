using Umbraco.Cms.Core.Packaging;
using uWarden.Security.Migrations;

namespace uWarden.Security.MigrationPlans
{
    public class SecurityMigrationPlan : PackageMigrationPlan
    {
        public SecurityMigrationPlan() : base("uWarden.Security")
        { }

        protected override void DefinePlan()
        {
            To<CreateTablesMigration>(Guid.Parse("a011bfa1-9460-4b04-afa5-9b60268b916f"));
            To<AddCacheAndCorsColumnsMigration>(Guid.Parse("3c1f7d0e-6f0b-4a53-8d0a-2b9b0f6f4e57"));
            To<GrantSectionToAdministratorsMigration>(Guid.Parse("e0b1c6a4-2f0e-4f0c-9a3b-7d5b8c1f2a90"));
            To<AddLockMigration>(Guid.Parse("7a4f2d19-5c3e-4b8e-8f61-0d9c2e7b1a34"));
        }
    }
}
