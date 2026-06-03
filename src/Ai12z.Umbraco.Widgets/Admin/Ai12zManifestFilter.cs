using System.Collections.Generic;

using Umbraco.Cms.Core.Dashboards;
using Umbraco.Cms.Core.Manifest;

namespace Ai12z.Umbraco.Widgets.Admin;

/// <summary>
/// Programmatically registers the ai12z backoffice dashboard, controller
/// script, and stylesheet.
///
/// Why this exists: Umbraco 13's manifest scanner only walks the host
/// application's physical <c>App_Plugins/</c> folder. It does NOT discover
/// <c>package.manifest</c> files that ship inside a Razor Class Library's
/// static-web-asset bundle (which is how this package delivers its UI).
/// Without this filter, the dashboard never appears in the backoffice even
/// though every asset is served correctly at
/// <c>/_content/Ai12z.Umbraco.Widgets/App_Plugins/Ai12z/...</c>.
///
/// Resource paths point at the static-web-asset URLs so they resolve in
/// any host that just installed the NuGet package — no copy step into the
/// consuming app's <c>App_Plugins</c> folder is required.
/// </summary>
internal sealed class Ai12zManifestFilter : IManifestFilter
{
    private const string BasePath =
        "/_content/Ai12z.Umbraco.Widgets/App_Plugins/Ai12z";

    public void Filter(List<PackageManifest> manifests)
    {
        manifests.Add(new PackageManifest
        {
            PackageName = "Ai12z.Umbraco.Widgets",
            Version = typeof(Ai12zManifestFilter).Assembly
                .GetName().Version?.ToString() ?? "0.1.0",
            Dashboards = new[]
            {
                new ManifestDashboard
                {
                    Alias = "ai12z.settings",
                    View = $"{BasePath}/views/settings.html",
                    Sections = new[] { "settings" },
                    Weight = 100,
                    AccessRules = new IAccessRule[]
                    {
                        new AccessRule
                        {
                            Type = AccessRuleType.Deny,
                            Value = "translator"
                        },
                        new AccessRule
                        {
                            Type = AccessRuleType.Grant,
                            Value = "admin"
                        }
                    }
                }
            },
            Scripts = new[]
            {
                $"{BasePath}/js/settings.controller.js"
            },
            Stylesheets = new[]
            {
                $"{BasePath}/css/settings.css"
            }
        });
    }
}
