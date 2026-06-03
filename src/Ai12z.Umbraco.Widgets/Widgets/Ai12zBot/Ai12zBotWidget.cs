using Ai12z.Umbraco.Widgets.Provisioning;

namespace Ai12z.Umbraco.Widgets.Widgets.Ai12zBot;

/// <summary>
/// ai12z per-page Chatbot widget — embeds an <c>&lt;ai12z-bot&gt;</c> web
/// component anchored on the page where it's dropped. Suppresses the
/// global auto-injected chatbot on the same page via
/// <c>window.__ai12zBotOverride = true</c> so authors can use this when
/// they want a non-floating placement (inside a section, sidebar, etc.).
///
/// Editable in the backoffice as a single optional <c>botConfigId</c>
/// override; rendered by the partials at
/// <c>Views/Partials/blocklist/Components/ai12zBot.cshtml</c> and
/// <c>Views/Partials/blockgrid/Components/ai12zBot.cshtml</c>.
/// </summary>
public static class Ai12zBotWidget
{
    public const string Alias = "ai12zBot";
    public const string Name = "ai12z Chatbot";
    public const string Description = "Embeds an ai12z chatbot on a specific page. Suppresses the global chatbot when present.";
    public const string Icon = "icon-chat";

    /// <summary>Property alias — keep in sync with the partial views.</summary>
    public const string BotConfigIdAlias = "botConfigId";

    public static WidgetElementTypeDefinition Definition { get; } = new(
        Alias: Alias,
        Name: Name,
        Description: Description,
        Icon: Icon,
        Properties: new[]
        {
            // Optional — empty falls back to Ai12zWidgetOptions.BotConfigId
            // from appsettings.json so authors only need to set this when
            // overriding the project default for this single placement.
            new WidgetPropertyDefinition(
                Alias: BotConfigIdAlias,
                Name: "Bot Config ID",
                Description: "Optional bot configuration ID from the ai12z portal — leave empty to use the project default from appsettings.json.",
                PropertyEditorAlias: "Umbraco.TextBox",
                Mandatory: false,
                SortOrder: 1),
        });
}
