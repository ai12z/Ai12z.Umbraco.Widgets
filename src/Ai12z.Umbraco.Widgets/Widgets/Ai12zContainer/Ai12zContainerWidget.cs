using Ai12z.Umbraco.Widgets.Provisioning;

namespace Ai12z.Umbraco.Widgets.Widgets.Ai12zContainer;

/// <summary>
/// ai12z Container widget — embeds an <c>&lt;ai12z-container&gt;</c> web
/// component that hosts a portal-defined template (carousels, listings,
/// calculators, custom widgets). The <c>parameters</c> field is a free-form
/// JSON string that the template consumes.
/// </summary>
public static class Ai12zContainerWidget
{
    public const string Alias = "ai12zContainer";
    public const string Name = "ai12z Container";
    public const string Description = "Embeds an ai12z container (carousels, listings, calculators, custom widgets).";
    public const string Icon = "icon-layout";

    public const string KeyNameAlias = "keyName";
    public const string InstanceIdAlias = "instanceId";
    public const string ParametersAlias = "parameters";

    public static WidgetElementTypeDefinition Definition { get; } = new(
        Alias: Alias,
        Name: Name,
        Description: Description,
        Icon: Icon,
        Properties: new[]
        {
            new WidgetPropertyDefinition(
                Alias: KeyNameAlias,
                Name: "Key Name",
                Description: "Container template key name (e.g. \"LocalRestaurants\"). Defined in the ai12z portal.",
                PropertyEditorAlias: "Umbraco.TextBox",
                Mandatory: true,
                SortOrder: 1),
            new WidgetPropertyDefinition(
                Alias: InstanceIdAlias,
                Name: "Instance ID",
                Description: "Optional unique instance ID for targeting this container with JavaScript.",
                PropertyEditorAlias: "Umbraco.TextBox",
                Mandatory: false,
                SortOrder: 2),
            new WidgetPropertyDefinition(
                Alias: ParametersAlias,
                Name: "Parameters",
                Description: "Optional JSON parameters for the container (e.g. {\"termYears\":\"15\"}).",
                PropertyEditorAlias: "Umbraco.TextArea",
                Mandatory: false,
                SortOrder: 3),
        });
}
