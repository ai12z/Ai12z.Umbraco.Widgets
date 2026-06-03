using Ai12z.Umbraco.Widgets.Widgets.Ai12zBot;
using Ai12z.Umbraco.Widgets.Widgets.Ai12zContainer;
using Ai12z.Umbraco.Widgets.Widgets.Ai12zCtaSearch;
using Ai12z.Umbraco.Widgets.Widgets.Ai12zForm;
using Ai12z.Umbraco.Widgets.Widgets.Ai12zKnowledgeBox;
using Ai12z.Umbraco.Widgets.Widgets.Ai12zSearchResults;

namespace Ai12z.Umbraco.Widgets.Provisioning;

/// <summary>
/// Default registry — lists every widget element type the package ships.
/// Add new widgets here when introducing them; the provisioner picks them up
/// on next boot and creates them on customer sites that don't already have
/// them.
/// </summary>
public class WidgetElementTypeRegistry : IWidgetElementTypeRegistry
{
    public IReadOnlyList<WidgetElementTypeDefinition> Definitions { get; } = new[]
    {
        Ai12zCtaSearchWidget.Definition,
        Ai12zBotWidget.Definition,
        Ai12zSearchResultsWidget.Definition,
        Ai12zKnowledgeBoxWidget.Definition,
        Ai12zFormWidget.Definition,
        Ai12zContainerWidget.Definition,
    };
}
