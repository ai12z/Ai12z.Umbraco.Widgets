using System.Text.Encodings.Web;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.Extensions.Options;

namespace Ai12z.Umbraco.Widgets.Components;

/// <summary>
/// Injects the ai12z floating chatbot before the closing <c>&lt;/body&gt;</c>
/// tag on every page when <see cref="Ai12zWidgetOptions.Enabled"/> is true.
/// Registered as an <see cref="ITagHelperComponent"/> so the host app needs
/// no layout edits or <c>_ViewImports.cshtml</c> changes.
/// </summary>
/// <remarks>
/// Per-page Bot blocks set <c>window.__ai12zBotOverride = true</c> before
/// this runs; the injected script checks that flag and skips insertion so
/// the per-page bot wins.
/// </remarks>
public class Ai12zBotInjector : TagHelperComponent
{
    // Admin/system surfaces that render their own &lt;body&gt; but should never
    // host the public-facing chatbot. ITagHelperComponent runs on every HTML
    // response, so we filter by request path here.
    private static readonly string[] ExcludedPathPrefixes =
    {
        "/umbraco",
        "/install",
    };

    private readonly Ai12zWidgetOptions _widget;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public Ai12zBotInjector(
        IOptionsSnapshot<Ai12zWidgetOptions> options,
        IHttpContextAccessor httpContextAccessor)
    {
        _widget = options.Value;
        _httpContextAccessor = httpContextAccessor;
    }

    public override int Order => 100;

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        if (!string.Equals(context.TagName, "body", StringComparison.OrdinalIgnoreCase))
            return;

        if (!_widget.Enabled || string.IsNullOrWhiteSpace(_widget.ProjectApiKey))
            return;

        var path = _httpContextAccessor.HttpContext?.Request.Path;
        if (path.HasValue)
        {
            foreach (var prefix in ExcludedPathPrefixes)
            {
                if (path.Value.StartsWithSegments(prefix, StringComparison.OrdinalIgnoreCase))
                    return;
            }
        }

        var mode = string.IsNullOrWhiteSpace(_widget.Mode) ? "prod" : _widget.Mode;
        var version = string.IsNullOrWhiteSpace(_widget.Version) ? "latest" : _widget.Version;

        // Values are admin-configurable but still untrusted for DOM injection —
        // encode for JS string context so stray quotes, </script>, or Unicode
        // specials can't break out of the single-quoted literals below.
        var encoder = JavaScriptEncoder.Default;
        var keyJs = encoder.Encode(_widget.ProjectApiKey);
        var modeJs = encoder.Encode(mode);
        var configIdJs = string.IsNullOrWhiteSpace(_widget.BotConfigId)
            ? ""
            : $"b.setAttribute('config-id','{encoder.Encode(_widget.BotConfigId)}');";

        output.PostContent.AppendHtml(
            Ai12zScriptLoader.GetHtml(version) +
            "<script>" +
            "if(!window.__ai12zBotOverride){" +
                "var b=document.createElement('ai12z-bot');" +
                $"b.setAttribute('data-key','{keyJs}');" +
                $"b.setAttribute('data-mode','{modeJs}');" +
                configIdJs +
                "document.body.appendChild(b);" +
            "}" +
            "</script>");
    }
}
