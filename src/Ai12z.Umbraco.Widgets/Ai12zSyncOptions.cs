namespace Ai12z.Umbraco.Widgets;

/// <summary>
/// Configuration for the ai12z bulk content sync. Bound from the
/// "Ai12z:Sync" subsection of appsettings.json. Sibling to
/// <see cref="Ai12zWidgetOptions"/> so widget config and sync config can be
/// toggled independently.
/// </summary>
public class Ai12zSyncOptions
{
    public const string SectionName = "Ai12z:Sync";

    /// <summary>
    /// Full ai12z connector ingestion URL. The bulk sync POSTs each item
    /// here, going through the same Lambda → cyanml pipeline as real-time
    /// webhooks so initial sync and webhook events share one extraction
    /// path. Example:
    /// <c>https://integration.ai12z.com/api/connector/umbraco?projectid={projectId}&amp;connectorconfigid={connectorConfigId}</c>
    /// </summary>
    public string Endpoint { get; set; } = string.Empty;

    /// <summary>
    /// Connector-level API key (ai12z portal → "Generate Keys" on the
    /// connector page). Sent as the <c>x-api-key</c> header on every
    /// request. Different from <see cref="Ai12zWidgetOptions.ProjectApiKey"/>.
    /// </summary>
    public string ConnectorApiKey { get; set; } = string.Empty;

    /// <summary>HTTP request timeout in seconds. Default: 30.</summary>
    public int TimeoutSeconds { get; set; } = 30;

    /// <summary>Max retry attempts on HTTP failure. Default: 2.</summary>
    public int MaxRetries { get; set; } = 2;

    /// <summary>
    /// Whether the bulk sync endpoint is reachable. Default: true. Set to
    /// false to disable <c>POST /ai12z/sync</c> without removing config.
    /// </summary>
    public bool Enabled { get; set; } = true;

    /// <summary>
    /// Emit per-event payloads on publish/unpublish/delete via the Umbraco
    /// notification pipeline. Default: true. Set to false when the customer
    /// prefers Umbraco's native Webhooks UI as the realtime source — running
    /// both at once would double-write each event into the vector store.
    /// Effective only when <see cref="Endpoint"/> is configured.
    /// </summary>
    public bool EmitContentEvents { get; set; } = true;
}
