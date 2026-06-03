using Microsoft.Extensions.Logging;

using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Notifications;

namespace Ai12z.Umbraco.Widgets.Provisioning;

/// <summary>
/// Runs <see cref="WidgetElementTypeProvisioner"/> once per application
/// start. UmbracoApplicationStartedNotification fires after the DI container
/// and content services are fully initialized, so it's safe to call
/// <c>IContentTypeService</c> from here.
/// </summary>
/// <remarks>
/// The provisioner itself is idempotent (create-only-if-absent), so running
/// on every boot is intentional — it lets the package add new widgets in a
/// future release without any flag-bump or reset on the customer side.
/// </remarks>
public class WidgetProvisioningHandler : INotificationAsyncHandler<UmbracoApplicationStartedNotification>
{
    private readonly WidgetElementTypeProvisioner _provisioner;
    private readonly ILogger<WidgetProvisioningHandler> _logger;

    public WidgetProvisioningHandler(
        WidgetElementTypeProvisioner provisioner,
        ILogger<WidgetProvisioningHandler> logger)
    {
        _provisioner = provisioner;
        _logger = logger;
    }

    public Task HandleAsync(UmbracoApplicationStartedNotification notification, CancellationToken cancellationToken)
    {
        try
        {
            _provisioner.Provision();
        }
        catch (Exception ex)
        {
            // Provisioner already swallows per-definition errors; this is the
            // outer net for catastrophic failures (e.g. registry threw on
            // resolution). Never re-throw — provisioning failure must not
            // crash the host.
            _logger.LogError(ex, "ai12z widgets: provisioning aborted unexpectedly.");
        }

        return Task.CompletedTask;
    }
}
