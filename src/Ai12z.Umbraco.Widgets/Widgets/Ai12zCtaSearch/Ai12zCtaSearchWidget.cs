using Ai12z.Umbraco.Widgets.Provisioning;

namespace Ai12z.Umbraco.Widgets.Widgets.Ai12zCtaSearch;

/// <summary>
/// ai12z CTA Search widget — embeds an <c>&lt;ai12z-cta&gt;</c> web component
/// that opens a search dialog. Editable in the backoffice as a single-field
/// element type (Config ID); rendered by the partials at
/// <c>Views/Partials/blocklist/Components/ai12zCtaSearch.cshtml</c> and
/// <c>Views/Partials/blockgrid/Components/ai12zCtaSearch.cshtml</c>.
/// </summary>
public static class Ai12zCtaSearchWidget
{
    public const string Alias = "ai12zCtaSearch";
    public const string Name = "ai12z CTA Search";
    public const string Description = "Embeds an ai12z CTA search dialog on the page.";
    public const string Icon = "icon-search";

    /// <summary>Property alias — keep in sync with the partial views.</summary>
    public const string ConfigIdAlias = "configId";

    public static WidgetElementTypeDefinition Definition { get; } = new(
        Alias: Alias,
        Name: Name,
        Description: Description,
        Icon: Icon,
        Properties: new[]
        {
            new WidgetPropertyDefinition(
                Alias: ConfigIdAlias,
                Name: "Config ID",
                Description: "Configuration ID from the ai12z portal — Web Controls → CTA Search.",
                PropertyEditorAlias: "Umbraco.TextBox",
                Mandatory: true,
                SortOrder: 1),
        });
}
