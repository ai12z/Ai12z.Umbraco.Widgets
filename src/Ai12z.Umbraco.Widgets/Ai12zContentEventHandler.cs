using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Web;
using Umbraco.Extensions;

namespace Ai12z.Umbraco.Widgets;

/// <summary>
/// Bridges Umbraco's notification pipeline to the ai12z connector ingestion
/// endpoint. One handler covers publish, unpublish, and delete so the
/// gating + opt-out logic lives in one place. Bulk sync (the manual /ai12z/sync
/// endpoint) and these realtime events both flow through
/// <see cref="Ai12zPayloadBuilder"/> so a published page produces the same
/// vector regardless of which path triggered the ingest.
///
/// Customers who prefer Umbraco's native Webhooks UI as the realtime source
/// flip <c>Ai12z:Sync:EmitContentEvents</c> to false in appsettings —
/// running both at once would double-write each event.
/// </summary>
public class Ai12zContentEventHandler :
    INotificationAsyncHandler<ContentPublishedNotification>,
    INotificationAsyncHandler<ContentUnpublishedNotification>,
    INotificationAsyncHandler<ContentDeletedNotification>
{
    private readonly IUmbracoContextFactory _contextFactory;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IOptionsMonitor<Ai12zSyncOptions> _options;
    private readonly ILogger<Ai12zContentEventHandler> _logger;

    public Ai12zContentEventHandler(
        IUmbracoContextFactory contextFactory,
        IServiceScopeFactory scopeFactory,
        IOptionsMonitor<Ai12zSyncOptions> options,
        ILogger<Ai12zContentEventHandler> logger)
    {
        _contextFactory = contextFactory;
        _scopeFactory = scopeFactory;
        _options = options;
        _logger = logger;
    }

    /// <summary>
    /// Publish: build the same rich payload bulk sync produces, one entry
    /// per published culture (or one invariant entry). Payloads are built
    /// synchronously inside the publish thread so the published cache and
    /// Umbraco context are still alive, then handed to a fire-and-forget
    /// background scope so the editor's "Save & Publish" click doesn't
    /// block on the Lambda round-trip.
    /// </summary>
    public Task HandleAsync(
        ContentPublishedNotification notification,
        CancellationToken cancellationToken)
    {
        if (!ShouldEmit())
        {
            return Task.CompletedTask;
        }

        var payloads = new List<Ai12zPayload>();
        try
        {
            using var ctxRef = _contextFactory.EnsureUmbracoContext();
            var contentCache = ctxRef.UmbracoContext.Content;
            if (contentCache is null)
            {
                return Task.CompletedTask;
            }

            foreach (var entity in notification.PublishedEntities)
            {
                var pub = contentCache.GetById(entity.Key);
                if (pub is null)
                {
                    // Cache hasn't picked up the new publish yet, or the
                    // entity is unroutable. Either way, nothing useful to
                    // send for this notification.
                    continue;
                }

                if (pub.ContentType.VariesByCulture())
                {
                    foreach (var culture in pub.Cultures.Keys)
                    {
                        if (!pub.IsPublished(culture))
                        {
                            continue;
                        }
                        var url = Ai12zPayloadBuilder.ResolveUrl(pub, culture);
                        payloads.Add(Ai12zPayloadBuilder.BuildPayload(pub, culture, url));
                    }
                }
                else
                {
                    var url = Ai12zPayloadBuilder.ResolveUrl(pub, string.Empty);
                    payloads.Add(Ai12zPayloadBuilder.BuildPayload(pub, string.Empty, url));
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "ai12z publish handler: failed to build payloads");
            return Task.CompletedTask;
        }

        if (payloads.Count > 0)
        {
            DispatchInBackground(payloads);
        }
        return Task.CompletedTask;
    }

    /// <summary>
    /// Unpublish currently emits the minimal <c>{ Id }</c> shape, which
    /// Lambda's <c>isDeleteEvent</c> treats as a full vector delete. Per-
    /// culture partial unpublish would need a <c>{ Id, Culture }</c> shape
    /// AND a Lambda-side change to honor it — out of scope for v1.
    /// </summary>
    public Task HandleAsync(
        ContentUnpublishedNotification notification,
        CancellationToken cancellationToken)
        => DispatchDeleteShape(notification.UnpublishedEntities);

    public Task HandleAsync(
        ContentDeletedNotification notification,
        CancellationToken cancellationToken)
        => DispatchDeleteShape(notification.DeletedEntities);

    private Task DispatchDeleteShape(IEnumerable<IContent> entities)
    {
        if (!ShouldEmit())
        {
            return Task.CompletedTask;
        }

        var payloads = entities
            .Select(e => new Ai12zPayload { Id = e.Key.ToString() })
            .ToList();

        if (payloads.Count > 0)
        {
            DispatchInBackground(payloads);
        }
        return Task.CompletedTask;
    }

    /// <summary>
    /// Returns false when the package is unconfigured or events are
    /// explicitly disabled. Reading <see cref="IOptionsMonitor{T}.CurrentValue"/>
    /// rather than a snapshot keeps the handler safe to resolve from any
    /// scope (notifications fire as singletons in some Umbraco versions).
    /// </summary>
    private bool ShouldEmit()
    {
        var opts = _options.CurrentValue;
        if (!opts.EmitContentEvents)
        {
            return false;
        }
        if (string.IsNullOrEmpty(opts.Endpoint))
        {
            // No endpoint configured — same effective state as "package
            // installed but not configured for sync". Silently skip rather
            // than spamming logs on every publish.
            return false;
        }
        return true;
    }

    /// <summary>
    /// Sends the payloads on a background task with its own DI scope so the
    /// editor's request thread returns immediately. Failures are swallowed
    /// after logging — Ai12zSender already has bounded retry, and a missed
    /// realtime event can be repaired by re-running bulk sync. Blocking the
    /// publish thread on a slow Lambda would freeze the backoffice, which
    /// is the worse failure mode.
    /// </summary>
    private void DispatchInBackground(IReadOnlyList<Ai12zPayload> payloads)
    {
        // Capture _scopeFactory and _logger by closure; do NOT capture any
        // scoped service from the publish request — its scope ends as soon
        // as HandleAsync returns.
        _ = Task.Run(async () =>
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var sender = scope.ServiceProvider.GetRequiredService<IAi12zSender>();
                foreach (var payload in payloads)
                {
                    try
                    {
                        await sender.SendAsync(payload);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex,
                            "ai12z event send failed for {Id} (culture={Culture})",
                            payload.Id, payload.Culture);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "ai12z event dispatcher: unexpected failure");
            }
        });
    }
}
