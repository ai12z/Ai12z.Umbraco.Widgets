using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Ai12z.Umbraco.Widgets.Admin;

/// <summary>
/// Layers admin-UI-managed settings on top of the appsettings.json values for
/// <see cref="Ai12zSyncOptions"/>. KV row present + non-empty → override.
/// KV row absent or empty → keep the appsettings value (the default layer).
///
/// One critical Umbraco-specific design choice: the admin UI exposes a single
/// <c>Content Sync Enabled</c> checkbox, but Umbraco has TWO package-driven
/// sync mechanisms (the bulk <c>POST /ai12z/sync</c> controller and the
/// realtime <c>Ai12zContentEventHandler</c>). One UI toggle = both flags
/// flipped together. The hybrid case (one on, one off) stays a power-user
/// appsettings.json knob — see <c>UMBRACO-ADMIN-UI.md</c>.
///
/// Resolves <see cref="Ai12zSettingsStore"/> via <see cref="IServiceScopeFactory"/>
/// rather than constructor-injecting it, because <c>IConfigureOptions{T}</c>
/// is registered as a singleton but <see cref="Umbraco.Cms.Core.Services.IKeyValueService"/>
/// is scoped. Capturing a scoped service in a singleton is the textbook DI
/// captive-dependency bug — looks fine on first request, then dies on cache
/// flush or app restart.
/// </summary>
public class Ai12zSyncOptionsConfigurator : IConfigureOptions<Ai12zSyncOptions>
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<Ai12zSyncOptionsConfigurator> _logger;

    public Ai12zSyncOptionsConfigurator(
        IServiceScopeFactory scopeFactory,
        ILogger<Ai12zSyncOptionsConfigurator> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    public void Configure(Ai12zSyncOptions options)
    {
        Ai12zSettings settings;
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var store = scope.ServiceProvider.GetRequiredService<Ai12zSettingsStore>();
            settings = store.Get();
        }
        catch (System.Exception ex)
        {
            // KV reads can fail before Umbraco's DB is ready (very early
            // startup) or after it goes away (shutdown). Don't crash the
            // whole options pipeline — the appsettings values are the
            // authoritative fallback.
            _logger.LogWarning(ex, "ai12z sync options: failed to read settings store; using appsettings");
            return;
        }

        if (!string.IsNullOrEmpty(settings.SyncEndpoint))
            options.Endpoint = settings.SyncEndpoint;

        if (!string.IsNullOrEmpty(settings.SyncConnectorApiKey))
            options.ConnectorApiKey = settings.SyncConnectorApiKey;

        // Single checkbox controls BOTH flags together — see class docs.
        if (settings.SyncEnabled.HasValue)
        {
            options.Enabled = settings.SyncEnabled.Value;
            options.EmitContentEvents = settings.SyncEnabled.Value;
        }
    }
}

/// <summary>
/// Mirror of <see cref="Ai12zSyncOptionsConfigurator"/> for the widget side.
/// </summary>
public class Ai12zWidgetOptionsConfigurator : IConfigureOptions<Ai12zWidgetOptions>
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<Ai12zWidgetOptionsConfigurator> _logger;

    public Ai12zWidgetOptionsConfigurator(
        IServiceScopeFactory scopeFactory,
        ILogger<Ai12zWidgetOptionsConfigurator> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    public void Configure(Ai12zWidgetOptions options)
    {
        Ai12zSettings settings;
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var store = scope.ServiceProvider.GetRequiredService<Ai12zSettingsStore>();
            settings = store.Get();
        }
        catch (System.Exception ex)
        {
            _logger.LogWarning(ex, "ai12z widget options: failed to read settings store; using appsettings");
            return;
        }

        if (settings.WidgetEnabled.HasValue)
            options.Enabled = settings.WidgetEnabled.Value;

        if (!string.IsNullOrEmpty(settings.WidgetProjectApiKey))
            options.ProjectApiKey = settings.WidgetProjectApiKey;

        if (!string.IsNullOrEmpty(settings.WidgetVersion))
            options.Version = settings.WidgetVersion;

        if (!string.IsNullOrEmpty(settings.WidgetBotConfigId))
            options.BotConfigId = settings.WidgetBotConfigId;
    }
}
