namespace Ai12z.Umbraco.Widgets.Provisioning;

/// <summary>
/// Source of element-type definitions the provisioner will create on the
/// customer's site. The package's default implementation lists the six
/// built-in widgets; tests or alternate hosts can substitute a different
/// implementation via DI.
/// </summary>
public interface IWidgetElementTypeRegistry
{
    IReadOnlyList<WidgetElementTypeDefinition> Definitions { get; }
}
