using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.Extensions.Options;

namespace Ai12z.Umbraco.Widgets.TagHelpers;

/// <summary>
/// Renders the ai12z CTA Search dialog at the tag's position. Requires a
/// <c>config-id</c> attribute (created in the ai12z portal under Web
/// Controls); without it the tag suppresses output rather than rendering
/// a broken widget.
/// </summary>
/// <example>
/// <code>&lt;ai12z-cta-search config-id="header-search" /&gt;</code>
/// </example>
[HtmlTargetElement("ai12z-cta-search", Attributes = "config-id")]
public class Ai12zCtaSearchTagHelper : Ai12zWidgetTagHelperBase
{
    public Ai12zCtaSearchTagHelper(IOptionsSnapshot<Ai12zWidgetOptions> options) : base(options) { }

    [HtmlAttributeName("config-id")]
    public string? ConfigId { get; set; }

    protected override string WebComponentTagName => "ai12z-cta";

    protected override bool HasRequiredAttributes(Ai12zWidgetOptions widget) =>
        !string.IsNullOrWhiteSpace(ConfigId);

    protected override void ApplyAttributes(TagHelperOutput output, Ai12zWidgetOptions widget)
    {
        output.Attributes.SetAttribute("config-id", ConfigId!);
    }
}
