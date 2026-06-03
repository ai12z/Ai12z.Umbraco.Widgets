using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Notifications;

namespace Ai12z.Umbraco.Widgets.Admin;

/// <summary>
/// Extracts the embedded backoffice language XML files (Lang/*.xml in the
/// assembly) to <c>{ContentRoot}/App_Plugins/Ai12z/Lang/</c> on app start.
///
/// Why: Umbraco 13's <c>LocalizedTextServiceFileSources</c> scans the host's
/// physical <c>App_Plugins/*/Lang/*.xml</c> for package translations. Lang
/// files shipped via RCL static-web-assets are never discovered (same
/// architectural quirk as the manifest scanner — see
/// <see cref="Ai12zManifestFilter"/>). Without translations the dashboard
/// tab renders as <c>[ai12z.settings]</c>, Umbraco's missing-translation
/// marker.
/// </summary>
/// <remarks>
/// Runs on every boot but is idempotent: existing files are NOT overwritten
/// so an admin can hand-edit the lang XML on a customer site and survive an
/// upgrade. To force a refresh, delete the file and restart.
/// </remarks>
public class Ai12zLanguageFileWriter
    : INotificationAsyncHandler<UmbracoApplicationStartedNotification>
{
    private const string ResourcePrefix = "Ai12z.Umbraco.Widgets.Lang.";
    private const string TargetSubdirectory = "App_Plugins/Ai12z/Lang";

    private readonly IHostEnvironment _env;
    private readonly ILogger<Ai12zLanguageFileWriter> _logger;

    public Ai12zLanguageFileWriter(
        IHostEnvironment env,
        ILogger<Ai12zLanguageFileWriter> logger)
    {
        _env = env;
        _logger = logger;
    }

    public Task HandleAsync(
        UmbracoApplicationStartedNotification notification,
        CancellationToken cancellationToken)
    {
        try
        {
            ExtractLanguageFiles();
        }
        catch (Exception ex)
        {
            // A missing translation only causes a [bracketed] tab title —
            // never break boot over a localization quirk.
            _logger.LogWarning(ex, "ai12z: failed to extract language files.");
        }

        return Task.CompletedTask;
    }

    private void ExtractLanguageFiles()
    {
        var assembly = typeof(Ai12zLanguageFileWriter).Assembly;
        var targetDir = Path.Combine(
            _env.ContentRootPath,
            TargetSubdirectory.Replace('/', Path.DirectorySeparatorChar));

        Directory.CreateDirectory(targetDir);

        foreach (var resourceName in assembly.GetManifestResourceNames())
        {
            if (!resourceName.StartsWith(ResourcePrefix, StringComparison.Ordinal) ||
                !resourceName.EndsWith(".xml", StringComparison.Ordinal))
            {
                continue;
            }

            // "Ai12z.Umbraco.Widgets.Lang.en-US.xml" → "en-US.xml"
            var filename = resourceName.Substring(ResourcePrefix.Length);
            var targetPath = Path.Combine(targetDir, filename);

            if (File.Exists(targetPath))
            {
                continue;
            }

            using var resourceStream = assembly.GetManifestResourceStream(resourceName);
            if (resourceStream is null)
            {
                _logger.LogWarning(
                    "ai12z: embedded resource '{Resource}' could not be opened.",
                    resourceName);
                continue;
            }

            using var fileStream = File.Create(targetPath);
            resourceStream.CopyTo(fileStream);

            _logger.LogInformation(
                "ai12z: wrote language file {Path}.",
                targetPath);
        }
    }
}
