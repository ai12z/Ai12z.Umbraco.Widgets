using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.Extensions.Options;

namespace Ai12z.Umbraco.Widgets.TagHelpers;

/// <summary>
/// Renders an ai12z Knowledge Box that answers a specific question inline.
/// Requires a <c>config-id</c> attribute (created in the ai12z portal under
/// Web Controls).
/// </summary>
/// <example>
/// <code>&lt;ai12z-knowledge-box config-id="faq-shipping" /&gt;</code>
/// </example>
[HtmlTargetElement("ai12z-knowledge-box", Attributes = "config-id")]
public class Ai12zKnowledgeBoxTagHelper : Ai12zWidgetTagHelperBase
{
    public Ai12zKnowledgeBoxTagHelper(IOptionsSnapshot<Ai12zWidgetOptions> options) : base(options) { }

    [HtmlAttributeName("config-id")]
    public string? ConfigId { get; set; }

    protected override string WebComponentTagName => "ai12z-knowledge-box";

    protected override bool HasRequiredAttributes(Ai12zWidgetOptions widget) =>
        !string.IsNullOrWhiteSpace(ConfigId);

    protected override void ApplyAttributes(TagHelperOutput output, Ai12zWidgetOptions widget)
    {
        output.Attributes.SetAttribute("config-id", ConfigId!);
    }
}
