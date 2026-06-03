using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.Extensions.Options;

using Ai12z.Umbraco.Widgets.Components;

namespace Ai12z.Umbraco.Widgets.TagHelpers;

/// <summary>
/// Shared logic for the per-widget Tag Helpers — pulls the project API key
/// and CDN version from <see cref="Ai12zWidgetOptions"/>, ensures the ai12z
/// web-component library is loaded once per page, and short-circuits the
/// render when the widget surface is disabled or unconfigured.
/// </summary>
/// <remarks>
/// Tag Helpers can target any HTML element name. Each subclass picks the
/// concrete <c>&lt;ai12z-...&gt;</c> tag and adds its own required attributes
/// in <see cref="ApplyAttributes"/>. The base class handles the common
/// concerns so the subclasses stay tiny.
/// </remarks>
public abstract class Ai12zWidgetTagHelperBase : TagHelper
{
    private readonly IOptionsSnapshot<Ai12zWidgetOptions> _options;

    protected Ai12zWidgetTagHelperBase(IOptionsSnapshot<Ai12zWidgetOptions> options)
    {
        _options = options;
    }

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        var widget = _options.Value;

        if (!widget.Enabled || string.IsNullOrWhiteSpace(widget.ProjectApiKey))
        {
            output.SuppressOutput();
            return;
        }

        if (!HasRequiredAttributes(widget))
        {
            output.SuppressOutput();
            return;
        }

        var mode = string.IsNullOrWhiteSpace(widget.Mode) ? "prod" : widget.Mode;
        var version = string.IsNullOrWhiteSpace(widget.Version) ? "latest" : widget.Version;

        // The script loader has its own client-side guard
        // (window.__ai12zLoaded), so emitting it before every widget tag is
        // safe — the second invocation onward is a no-op in the browser.
        output.PreElement.AppendHtml(Ai12zScriptLoader.GetHtml(version));

        output.TagName = WebComponentTagName;
        output.TagMode = TagMode.StartTagAndEndTag;
        output.Attributes.SetAttribute("data-key", widget.ProjectApiKey);
        output.Attributes.SetAttribute("data-mode", mode);

        ApplyAttributes(output, widget);
    }

    /// <summary>
    /// The <c>&lt;ai12z-...&gt;</c> custom-element tag the widget renders to.
    /// </summary>
    protected abstract string WebComponentTagName { get; }

    /// <summary>
    /// Hook for subclasses to inspect/copy widget-specific attributes (e.g.
    /// config-id, key-name) onto the rendered tag.
    /// </summary>
    protected abstract void ApplyAttributes(TagHelperOutput output, Ai12zWidgetOptions widget);

    /// <summary>
    /// Allow a subclass to refuse to render when its required attributes are
    /// missing (e.g. CTA Search needs a config-id).
    /// </summary>
    protected virtual bool HasRequiredAttributes(Ai12zWidgetOptions widget) => true;
}
