using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.Extensions.Options;

namespace Ai12z.Umbraco.Widgets.TagHelpers;

/// <summary>
/// Renders an ai12z Container (carousels, listings, calculators). Requires
/// a <c>key-name</c> attribute (created in the ai12z portal under
/// Containers).
/// </summary>
/// <example>
/// <code>&lt;ai12z-container key-name="featured-products" /&gt;</code>
/// </example>
[HtmlTargetElement("ai12z-container", Attributes = "key-name")]
public class Ai12zContainerTagHelper : Ai12zWidgetTagHelperBase
{
    public Ai12zContainerTagHelper(IOptionsSnapshot<Ai12zWidgetOptions> options) : base(options) { }

    [HtmlAttributeName("key-name")]
    public string? KeyName { get; set; }

    protected override string WebComponentTagName => "ai12z-container";

    protected override bool HasRequiredAttributes(Ai12zWidgetOptions widget) =>
        !string.IsNullOrWhiteSpace(KeyName);

    protected override void ApplyAttributes(TagHelperOutput output, Ai12zWidgetOptions widget)
    {
        output.Attributes.SetAttribute("key-name", KeyName!);
    }
}
