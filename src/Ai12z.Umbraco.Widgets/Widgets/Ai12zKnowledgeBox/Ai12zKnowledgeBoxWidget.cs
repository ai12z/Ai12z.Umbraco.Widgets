using Ai12z.Umbraco.Widgets.Provisioning;

namespace Ai12z.Umbraco.Widgets.Widgets.Ai12zKnowledgeBox;

/// <summary>
/// ai12z Knowledge Box widget — embeds an
/// <c>&lt;ai12z-knowledge-box&gt;</c> web component that answers a
/// specific question inline. Useful for FAQ pages and product detail
/// pages where you want a topic-scoped Q&amp;A surface.
/// </summary>
public static class Ai12zKnowledgeBoxWidget
{
    public const string Alias = "ai12zKnowledgeBox";
    public const string Name = "ai12z Knowledge Box";
    public const string Description = "Embeds an ai12z knowledge box that answers a specific question.";
    public const string Icon = "icon-help-alt";

    public const string ConfigIdAlias = "configId";
    public const string QuestionAlias = "question";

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
                Description: "Configuration ID from the ai12z portal — Web Controls → Knowledge Box.",
                PropertyEditorAlias: "Umbraco.TextBox",
                Mandatory: true,
                SortOrder: 1),
            new WidgetPropertyDefinition(
                Alias: QuestionAlias,
                Name: "Question",
                Description: "Optional initial question. Leave empty to use the portal config default.",
                PropertyEditorAlias: "Umbraco.TextBox",
                Mandatory: false,
                SortOrder: 2),
        });
}
