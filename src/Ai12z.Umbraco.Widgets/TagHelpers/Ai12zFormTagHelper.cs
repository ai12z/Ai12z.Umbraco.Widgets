using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.Extensions.Options;

namespace Ai12z.Umbraco.Widgets.TagHelpers;

/// <summary>
/// Renders an ai12z Form (contact, lead capture, support). Requires a
/// <c>key-name</c> attribute (created in the ai12z portal under Forms).
/// </summary>
/// <example>
/// <code>&lt;ai12z-form key-name="contact-us" /&gt;</code>
/// </example>
[HtmlTargetElement("ai12z-form", Attributes = "key-name")]
public class Ai12zFormTagHelper : Ai12zWidgetTagHelperBase
{
    public Ai12zFormTagHelper(IOptionsSnapshot<Ai12zWidgetOptions> options) : base(options) { }

    [HtmlAttributeName("key-name")]
    public string? KeyName { get; set; }

    protected override string WebComponentTagName => "ai12z-form";

    protected override bool HasRequiredAttributes(Ai12zWidgetOptions widget) =>
        !string.IsNullOrWhiteSpace(KeyName);

    protected override void ApplyAttributes(TagHelperOutput output, Ai12zWidgetOptions widget)
    {
        output.Attributes.SetAttribute("key-name", KeyName!);
    }
}
