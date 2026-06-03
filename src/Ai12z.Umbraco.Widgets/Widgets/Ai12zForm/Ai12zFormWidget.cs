using Ai12z.Umbraco.Widgets.Provisioning;

namespace Ai12z.Umbraco.Widgets.Widgets.Ai12zForm;

/// <summary>
/// ai12z Form widget — embeds an <c>&lt;ai12z-form&gt;</c> web component
/// that renders a form template defined in the ai12z portal (contact, lead
/// capture, support request, etc.).
/// </summary>
public static class Ai12zFormWidget
{
    public const string Alias = "ai12zForm";
    public const string Name = "ai12z Form";
    public const string Description = "Embeds an ai12z form (contact, lead capture, support request, etc.).";
    public const string Icon = "icon-edit";

    public const string KeyNameAlias = "keyName";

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
                Description: "Form template key name (e.g. \"contact_us\"). Defined in the ai12z portal.",
                PropertyEditorAlias: "Umbraco.TextBox",
                Mandatory: true,
                SortOrder: 1),
        });
}
