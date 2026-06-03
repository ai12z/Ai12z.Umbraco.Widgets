using System.Text.Encodings.Web;

namespace Ai12z.Umbraco.Widgets.Components;

/// <summary>
/// Shared script/CSS loader for ai12z Stencil web components. Uses a dedup
/// guard (<c>window.__ai12zLoaded</c>) so the CDN resources are only loaded
/// once per page even when multiple ai12z widgets appear together.
/// </summary>
/// <remarks>
/// Output is consumed via <c>@Html.Raw</c> in widget Razor views. All
/// interpolated values (CDN URLs derived from the admin-configurable version)
/// are encoded with <see cref="JavaScriptEncoder"/> before embedding, so the
/// <c>Raw</c> call does not introduce an XSS vector.
/// </remarks>
public static class Ai12zScriptLoader
{
    private const string CdnBaseTemplate = "https://cdn.ai12z.net/pkg/ai12z@{0}/dist";

    public static string GetHtml(string version = "latest")
    {
        var encoder = JavaScriptEncoder.Default;
        var cdnBase = string.Format(CdnBaseTemplate, version);
        var jsUrl = encoder.Encode($"{cdnBase}/esm/library.js");
        var cssUrl = encoder.Encode($"{cdnBase}/library/library.css");

        return
            "<script>" +
            "if(!window.__ai12zLoaded){" +
                "window.__ai12zLoaded=true;" +
                "var l=document.createElement('link');" +
                "l.rel='stylesheet';" +
                $"l.href='{cssUrl}';" +
                "document.head.appendChild(l);" +
                "var s=document.createElement('script');" +
                "s.type='module';" +
                $"s.src='{jsUrl}';" +
                "document.head.appendChild(s);" +
            "}" +
            "</script>";
    }
}
