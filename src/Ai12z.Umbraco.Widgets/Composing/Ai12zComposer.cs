using Ai12z.Umbraco.Widgets.Admin;
using Ai12z.Umbraco.Widgets.Components;
using Ai12z.Umbraco.Widgets.Provisioning;

using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.DependencyInjection;
using Umbraco.Cms.Core.Manifest;
using Umbraco.Cms.Core.Notifications;

namespace Ai12z.Umbraco.Widgets.Composing;

/// <summary>
/// Wires the ai12z widgets package into Umbraco at app start.
///
/// Discovered automatically by Umbraco's <c>AddComposers()</c> call, which the
/// host's <c>Program.cs</c> already invokes when chaining onto
/// <c>CreateUmbracoBuilder()</c>. No explicit registration line is required —
/// installing the NuGet package is enough to activate the connector.
/// </summary>
public class Ai12zComposer : IComposer
{
    public void Compose(IUmbracoBuilder builder)
    {
        IConfiguration configuration = builder.Config;

        builder.Services.Configure<Ai12zWidgetOptions>(
            configuration.GetSection(Ai12zWidgetOptions.SectionName));
        builder.Services.Configure<Ai12zSyncOptions>(
            configuration.GetSection(Ai12zSyncOptions.SectionName));

        // Transient matches the Kentico integration and the ASP.NET Core
        // default for tag helper components — a fresh injector per request
        // avoids leaking per-request state across pages.
        builder.Services.AddHttpContextAccessor();
        builder.Services.AddTransient<ITagHelperComponent, Ai12zBotInjector>();

        // Provisioning: registry is a stateless list, provisioner reads it
        // and creates element types on boot. The notification handler is
        // the only piece Umbraco needs to know about.
        builder.Services.AddSingleton<IWidgetElementTypeRegistry, WidgetElementTypeRegistry>();
        builder.Services.AddTransient<WidgetElementTypeProvisioner>();
        builder.AddNotificationAsyncHandler<UmbracoApplicationStartedNotification, WidgetProvisioningHandler>();

        // Backoffice translations: extract embedded Lang/*.xml to
        // {ContentRoot}/App_Plugins/Ai12z/Lang/ on boot so Umbraco 13's
        // standard lang scanner picks them up. Otherwise the dashboard tab
        // renders as [ai12z.settings].
        builder.AddNotificationAsyncHandler<UmbracoApplicationStartedNotification, Ai12zLanguageFileWriter>();

        // Realtime content events: publish/unpublish/delete fan out to the
        // ai12z connector ingestion endpoint via the same Ai12zSender used
        // by bulk sync. Gated by Ai12z:Sync:EmitContentEvents (default true)
        // so customers who prefer Umbraco's native Webhooks UI can opt out
        // — running both at once would double-write each event into the
        // vector store. Effective only when Ai12z:Sync:Endpoint is set.
        builder.AddNotificationAsyncHandler<ContentPublishedNotification, Ai12zContentEventHandler>();
        builder.AddNotificationAsyncHandler<ContentUnpublishedNotification, Ai12zContentEventHandler>();
        builder.AddNotificationAsyncHandler<ContentDeletedNotification, Ai12zContentEventHandler>();

        // Bulk sync. HttpClient timeout pulled from IOptionsMonitor so the
        // root provider used by HttpClientFactory can read it (scoped
        // IOptionsSnapshot can't be resolved from the root scope).
        builder.Services.AddHttpClient<IAi12zSender, Ai12zSender>((sp, client) =>
        {
            var sync = sp.GetRequiredService<IOptionsMonitor<Ai12zSyncOptions>>().CurrentValue;
            client.Timeout = TimeSpan.FromSeconds(sync.TimeoutSeconds > 0 ? sync.TimeoutSeconds : 30);
        });
        // Scoped — IUmbracoContextFactory is scoped, and we resolve it
        // inside the service. Singleton would capture the first request's
        // root scope and break on the next request.
        builder.Services.AddScoped<IAi12zSyncService, Ai12zSyncService>();

        // Force MVC discovery of Ai12zSyncController + SettingsController.
        // RCLs are normally auto-registered as application parts, but
        // Umbraco's AddBackOffice/AddWebsite pipeline can mask that
        // registration — empirically, /ai12z/sync 404s without this explicit
        // add. Idempotent: AddApplicationPart de-duplicates by assembly.
        builder.Services.AddControllers()
            .AddApplicationPart(typeof(Ai12zSyncController).Assembly);

        // Admin UI: settings store + override layer + JSON API controller.
        // The dashboard view, controller, and stylesheet ship in
        // wwwroot/App_Plugins/Ai12z/ as RCL static web assets. Umbraco 13's
        // manifest scanner only walks the host's physical App_Plugins/ folder
        // and never sees package.manifest files served from /_content/, so we
        // register the dashboard programmatically via IManifestFilter (paths
        // point at the static-web-asset URLs).
        builder.ManifestFilters().Append<Ai12zManifestFilter>();

        // Scoped lifetime for the store: IKeyValueService is scoped, and
        // capturing it from a singleton breaks on cache flush.
        builder.Services.AddScoped<Ai12zSettingsStore>();
        // Singleton because IConfigureOptions<T> is resolved as singleton by
        // the options factory. The configurator opens its own scope to read
        // the scoped store — see Ai12zKeyValueOptionsConfigurator class doc.
        builder.Services.AddSingleton<IConfigureOptions<Ai12zSyncOptions>, Ai12zSyncOptionsConfigurator>();
        builder.Services.AddSingleton<IConfigureOptions<Ai12zWidgetOptions>, Ai12zWidgetOptionsConfigurator>();
    }
}
