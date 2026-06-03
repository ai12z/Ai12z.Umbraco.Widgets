namespace Ai12z.Umbraco.Widgets.Provisioning;

/// <summary>
/// Declarative description of an Umbraco element type that the provisioner
/// will create on the customer's site if it doesn't already exist. Each
/// widget in the package contributes one of these to
/// <see cref="IWidgetElementTypeRegistry"/>.
/// </summary>
/// <param name="Alias">
/// Element type alias (camelCase). Becomes the partial-view filename
/// convention: <c>Views/Partials/blocklist/Components/{alias}.cshtml</c>.
/// Must be unique across all element types in the customer's install — we
/// namespace ours with the <c>ai12z</c> prefix.
/// </param>
/// <param name="Name">Backoffice display name shown in the block picker.</param>
/// <param name="Description">Tooltip / longer description in the block picker.</param>
/// <param name="Icon">
/// Umbraco icon class — e.g. <c>icon-magnifier</c>, <c>icon-chat</c>. Shown
/// in the "Add block" palette so editors can scan visually.
/// </param>
/// <param name="Properties">
/// Editable fields on the block. Order matters — controls the layout in the
/// block edit modal.
/// </param>
public record WidgetElementTypeDefinition(
    string Alias,
    string Name,
    string Description,
    string Icon,
    IReadOnlyList<WidgetPropertyDefinition> Properties);
