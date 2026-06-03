namespace Ai12z.Umbraco.Widgets.Provisioning;

/// <summary>
/// Declarative description of a single property on a widget element type.
/// The provisioner translates this into an Umbraco <c>PropertyType</c> bound
/// to the default Data Type for the requested editor alias.
/// </summary>
/// <param name="Alias">Property alias used by Razor partials (camelCase).</param>
/// <param name="Name">Backoffice label.</param>
/// <param name="Description">Help text shown beneath the field. Optional.</param>
/// <param name="PropertyEditorAlias">
/// Umbraco property editor alias — e.g. <c>Umbraco.TextBox</c>,
/// <c>Umbraco.TextArea</c>, <c>Umbraco.TrueFalse</c>. The provisioner looks
/// up the default Data Type registered for this editor.
/// </param>
/// <param name="Mandatory">If true, editors cannot save the block without a value.</param>
/// <param name="SortOrder">Display order within the property group.</param>
public record WidgetPropertyDefinition(
    string Alias,
    string Name,
    string? Description,
    string PropertyEditorAlias,
    bool Mandatory,
    int SortOrder);
