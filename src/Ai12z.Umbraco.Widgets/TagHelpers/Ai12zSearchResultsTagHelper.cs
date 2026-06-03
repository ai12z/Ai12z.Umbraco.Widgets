using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.Extensions.Options;

namespace Ai12z.Umbraco.Widgets.TagHelpers;

/// <summary>
/// Renders a full ai12z Search Results page. Requires a <c>config-id</c>
/// attribute. Note the underlying web-component tag is
/// <c>&lt;search-results-page&gt;</c> (no ai12z- prefix); the Tag Helper
/// translates so the customer-facing markup stays consistent with the
/// other ai12z widgets.
/// </summary>
/// <example>
/// <code>&lt;ai12z-search-results config-id="site-search" /&gt;</code>
/// </example>
[HtmlTargetElement("ai12z-search-results", Attributes = "config-id")]
public class Ai12zSearchResultsTagHelper : Ai12zWidgetTagHelperBase
{
    public Ai12zSearchResultsTagHelper(IOptionsSnapshot<Ai12zWidgetOptions> options) : base(options) { }

    [HtmlAttributeName("config-id")]
    public string? ConfigId { get; set; }

    protected override string WebComponentTagName => "search-results-page";

    protected override bool HasRequiredAttributes(Ai12zWidgetOptions widget) =>
        !string.IsNullOrWhiteSpace(ConfigId);

    protected override void ApplyAttributes(TagHelperOutput output, Ai12zWidgetOptions widget)
    {
        output.Attributes.SetAttribute("config-id", ConfigId!);
    }
}
