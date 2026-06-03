using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

using Umbraco.Cms.Web.BackOffice.Controllers;
using Umbraco.Cms.Web.Common.Attributes;

namespace Ai12z.Umbraco.Widgets.Admin;

/// <summary>
/// Backoffice JSON API for the ai12z settings dashboard. Routes under
/// <c>/umbraco/backoffice/Ai12z/Settings/{action}</c>.
///
/// <see cref="UmbracoAuthorizedJsonController"/> auto-checks the backoffice
/// auth cookie — anyone hitting these endpoints without a valid backoffice
/// session gets a 401 before our action runs. The
/// <see cref="PluginControllerAttribute"/> sets the route area to "Ai12z" so
/// <c>MapControllers()</c> in the host's <c>Program.cs</c> picks it up at the
/// expected URL (the dashboard's settings.controller.js hardcodes this URL).
/// </summary>
[PluginController("Ai12z")]
public class SettingsController : UmbracoAuthorizedJsonController
{
    private readonly Ai12zSettingsStore _store;
    private readonly IOptionsSnapshot<Ai12zSyncOptions> _syncOptions;
    private readonly IOptionsSnapshot<Ai12zWidgetOptions> _widgetOptions;

    public SettingsController(
        Ai12zSettingsStore store,
        IOptionsSnapshot<Ai12zSyncOptions> syncOptions,
        IOptionsSnapshot<Ai12zWidgetOptions> widgetOptions)
    {
        _store = store;
        _syncOptions = syncOptions;
        _widgetOptions = widgetOptions;
    }

    /// <summary>
    /// Returns the merged effective config — UI-stored values take precedence,
    /// appsettings.json fills the gaps. Sensitive fields are returned in
    /// plaintext (the backoffice channel is authenticated and HTTPS by
    /// convention) but the UI masks them in the rendered form.
    /// </summary>
    [HttpGet]
    public IActionResult Get()
    {
        var stored = _store.Get();
        var effectiveSync = _syncOptions.Value;
        var effectiveWidget = _widgetOptions.Value;

        return new JsonResult(new
        {
            // Effective values: what the package will actually use right now.
            // UI binds to these so the form reflects the merged truth.
            sync = new
            {
                endpoint = !string.IsNullOrEmpty(stored.SyncEndpoint)
                    ? stored.SyncEndpoint : effectiveSync.Endpoint,
                connectorApiKey = !string.IsNullOrEmpty(stored.SyncConnectorApiKey)
                    ? stored.SyncConnectorApiKey : effectiveSync.ConnectorApiKey,
                // Tri-state: the UI shows the explicit stored value, or the
                // effective (appsettings) value if nothing's been saved yet.
                enabled = stored.SyncEnabled ?? effectiveSync.Enabled,
            },
            widget = new
            {
                enabled = stored.WidgetEnabled ?? effectiveWidget.Enabled,
                projectApiKey = !string.IsNullOrEmpty(stored.WidgetProjectApiKey)
                    ? stored.WidgetProjectApiKey : effectiveWidget.ProjectApiKey,
                version = !string.IsNullOrEmpty(stored.WidgetVersion)
                    ? stored.WidgetVersion : effectiveWidget.Version,
                botConfigId = !string.IsNullOrEmpty(stored.WidgetBotConfigId)
                    ? stored.WidgetBotConfigId : effectiveWidget.BotConfigId,
            },
            // Tells the UI whether the customer has any UI-stored values at
            // all. Used to render an "appsettings.json-only" notice when the
            // dashboard is opened before any save.
            hasStoredOverrides =
                !string.IsNullOrEmpty(stored.SyncEndpoint) ||
                !string.IsNullOrEmpty(stored.SyncConnectorApiKey) ||
                stored.SyncEnabled.HasValue ||
                stored.WidgetEnabled.HasValue ||
                !string.IsNullOrEmpty(stored.WidgetProjectApiKey) ||
                !string.IsNullOrEmpty(stored.WidgetVersion) ||
                !string.IsNullOrEmpty(stored.WidgetBotConfigId),
        });
    }

    public class SaveDto
    {
        public SyncSection? Sync { get; set; }
        public WidgetSection? Widget { get; set; }

        public class SyncSection
        {
            public string? Endpoint { get; set; }
            public string? ConnectorApiKey { get; set; }
            public bool? Enabled { get; set; }
        }

        public class WidgetSection
        {
            public bool? Enabled { get; set; }
            public string? ProjectApiKey { get; set; }
            public string? Version { get; set; }
            public string? BotConfigId { get; set; }
        }
    }

    [HttpPost]
    public IActionResult Save([FromBody] SaveDto dto)
    {
        if (dto is null) return BadRequest();

        _store.Save(new Ai12zSettings
        {
            SyncEndpoint = dto.Sync?.Endpoint ?? string.Empty,
            SyncConnectorApiKey = dto.Sync?.ConnectorApiKey ?? string.Empty,
            SyncEnabled = dto.Sync?.Enabled,
            WidgetEnabled = dto.Widget?.Enabled,
            WidgetProjectApiKey = dto.Widget?.ProjectApiKey ?? string.Empty,
            WidgetVersion = dto.Widget?.Version ?? string.Empty,
            WidgetBotConfigId = dto.Widget?.BotConfigId ?? string.Empty,
        });

        return Ok(new { success = true });
    }
}
