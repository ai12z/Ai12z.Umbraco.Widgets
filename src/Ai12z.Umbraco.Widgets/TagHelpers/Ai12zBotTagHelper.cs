using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.Extensions.Options;

namespace Ai12z.Umbraco.Widgets.TagHelpers;

/// <summary>
/// Renders the ai12z chatbot inline at the tag's position. Optional
/// <c>config-id</c> attribute overrides the project default from
/// <c>Ai12z:Widget:BotConfigId</c> in appsettings.json.
/// </summary>
/// <example>
/// <code>
/// &lt;ai12z-bot /&gt;
/// &lt;ai12z-bot config-id="support" /&gt;
/// </code>
/// </example>
[HtmlTargetElement("ai12z-bot")]
public class Ai12zBotTagHelper : Ai12zWidgetTagHelperBase
{
    public Ai12zBotTagHelper(IOptionsSnapshot<Ai12zWidgetOptions> options) : base(options) { }

    public string? ConfigId { get; set; }

    protected override string WebComponentTagName => "ai12z-bot";

    protected override void ApplyAttributes(TagHelperOutput output, Ai12zWidgetOptions widget)
    {
        var resolved = string.IsNullOrWhiteSpace(ConfigId) ? widget.BotConfigId : ConfigId;
        if (!string.IsNullOrWhiteSpace(resolved))
        {
            output.Attributes.SetAttribute("config-id", resolved);
        }
    }
}
