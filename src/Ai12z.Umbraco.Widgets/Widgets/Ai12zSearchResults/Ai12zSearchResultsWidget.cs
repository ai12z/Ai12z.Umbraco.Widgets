using Ai12z.Umbraco.Widgets.Provisioning;

namespace Ai12z.Umbraco.Widgets.Widgets.Ai12zSearchResults;

/// <summary>
/// ai12z Search Results widget — embeds a <c>&lt;search-results-page&gt;</c>
/// web component anchored on the page where it's dropped. Typically placed
/// on a dedicated /search page.
/// </summary>
public static class Ai12zSearchResultsWidget
{
    public const string Alias = "ai12zSearchResults";
    public const string Name = "ai12z Search Results";
    public const string Description = "Embeds an ai12z search results page.";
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
                Description: "Configuration ID from the ai12z portal — Web Controls → Search Results.",
                PropertyEditorAlias: "Umbraco.TextBox",
                Mandatory: true,
                SortOrder: 1),
        });
}
