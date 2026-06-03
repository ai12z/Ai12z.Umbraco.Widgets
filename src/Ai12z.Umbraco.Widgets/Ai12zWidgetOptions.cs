namespace Ai12z.Umbraco.Widgets;

/// <summary>
/// Configuration for the ai12z widget package. Bound from the
/// "Ai12z:Widget" subsection of appsettings.json so the same top-level
/// "Ai12z" key can later host content-sync configuration without a schema
/// conflict.
/// </summary>
public class Ai12zWidgetOptions
{
    public const string SectionName = "Ai12z:Widget";

    /// <summary>
    /// Project-level API key (ai12z portal → Project Settings → API Keys).
    /// Rendered as the <c>data-key</c> attribute on every ai12z web component.
    /// </summary>
    public string ProjectApiKey { get; set; } = string.Empty;

    /// <summary>
    /// Environment mode: "prod", "dev", or "local". Default: "prod".
    /// </summary>
    public string Mode { get; set; } = "prod";

    /// <summary>
    /// Optional bot configuration ID for customized chatbot appearance /
    /// behavior. Empty uses the project default.
    /// </summary>
    public string BotConfigId { get; set; } = string.Empty;

    /// <summary>
    /// When true, the floating chatbot is injected into every page via the
    /// <see cref="Components.Ai12zBotInjector"/> tag helper. Per-page Bot
    /// blocks still suppress the global injection via
    /// <c>window.__ai12zBotOverride</c>.
    /// </summary>
    public bool Enabled { get; set; } = false;

    /// <summary>
    /// ai12z web component library version served from the CDN.
    /// Examples: "latest", "3.10.0". Default: "latest".
    /// </summary>
    public string Version { get; set; } = "latest";
}
