using Umbraco.Cms.Core.Packaging;
using Umbraco.Cms.Infrastructure.Migrations;

namespace Ai12z.Umbraco.Widgets.Packaging;

/// <summary>
/// Registers <c>Ai12z.Umbraco.Widgets</c> in the backoffice
/// <strong>Packages → Installed Packages</strong> list. Cosmetic-only at v0.x —
/// schema is still provisioned at runtime via
/// <see cref="Provisioning.WidgetElementTypeProvisioner"/>. The single
/// <see cref="NoopMigration"/> exists because <see cref="PackageMigrationPlan"/>
/// requires at least one transition to register state and surface in the UI.
/// </summary>
/// <remarks>
/// When v1.0 moves schema delivery from code-first to migration-driven, real
/// migrations append to this plan. Existing v0.x customers run the new
/// migrations on upgrade; the noop entry has already been applied so it's
/// skipped. The transition Guid below is permanent — never change it.
/// </remarks>
public class Ai12zWidgetsPackageMigrationPlan : PackageMigrationPlan
{
    // The constructor argument is what Umbraco shows in the backoffice and
    // uses as the lookup key for state. Never change it after release —
    // doing so orphans existing customers' migration state.
    public Ai12zWidgetsPackageMigrationPlan() : base("Ai12z.Umbraco.Widgets")
    {
    }

    protected override void DefinePlan()
    {
        To<NoopMigration>(new Guid("8a9d1e80-3c1e-4f7a-9b2d-0e1f2a3c4d5e"));
    }
}

internal class NoopMigration : MigrationBase
{
    public NoopMigration(IMigrationContext context) : base(context) { }

    protected override void Migrate()
    {
        // Intentional noop — see Ai12zWidgetsPackageMigrationPlan summary.
    }
}
