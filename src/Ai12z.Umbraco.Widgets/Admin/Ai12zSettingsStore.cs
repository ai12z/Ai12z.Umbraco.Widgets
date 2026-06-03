using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Logging;

using Umbraco.Cms.Core.Services;

namespace Ai12z.Umbraco.Widgets.Admin;

/// <summary>
/// DTO carrying the full set of admin-managed settings between the controller,
/// the AngularJS view, and the options configurator. Sensitive fields are
/// transferred in plaintext on the wire (it's a backoffice-authenticated
/// channel) but persisted DataProtection-protected at rest.
/// </summary>
public class Ai12zSettings
{
    // ── Sync ──────────────────────────────────────────────────────────
    public string SyncEndpoint { get; set; } = string.Empty;
    public string SyncConnectorApiKey { get; set; } = string.Empty;
    /// <summary>
    /// Tri-state: <c>null</c> means "not set via UI — fall through to
    /// appsettings". A single Content Sync Enabled checkbox in the UI maps
    /// to BOTH <see cref="Ai12zSyncOptions.Enabled"/> and
    /// <see cref="Ai12zSyncOptions.EmitContentEvents"/>.
    /// </summary>
    public bool? SyncEnabled { get; set; }

    // ── Widget ────────────────────────────────────────────────────────
    public bool? WidgetEnabled { get; set; }
    public string WidgetProjectApiKey { get; set; } = string.Empty;
    public string WidgetVersion { get; set; } = string.Empty;
    public string WidgetBotConfigId { get; set; } = string.Empty;
}

/// <summary>
/// Persists ai12z admin-managed settings via Umbraco's built-in
/// <see cref="IKeyValueService"/>. Sensitive fields are wrapped with the
/// ASP.NET Core DataProtection API before write so a stolen DB dump doesn't
/// leak API keys.
///
/// Why <c>IKeyValueService</c> over a custom table: the table survives
/// Umbraco's own v13 → v15 schema migration unchanged, so customer settings
/// carry over for free at upgrade time. Single biggest upgrade-story win.
/// See <c>UMBRACO-VERSION-UPGRADE-STRATEGY.md</c>.
/// </summary>
public class Ai12zSettingsStore
{
    private readonly IKeyValueService _kv;
    private readonly IDataProtector _protector;
    private readonly ILogger<Ai12zSettingsStore> _logger;

    // KV keys live under one prefix so Umbraco's internal keys never collide
    // and a future "delete all my ai12z settings" admin action can prefix-scan.
    private const string Prefix = "Ai12z.Settings.";
    private const string KeySyncEndpoint = Prefix + "Sync.Endpoint";
    private const string KeySyncConnectorApiKey = Prefix + "Sync.ConnectorApiKey";
    private const string KeySyncEnabled = Prefix + "Sync.Enabled";
    private const string KeyWidgetEnabled = Prefix + "Widget.Enabled";
    private const string KeyWidgetProjectApiKey = Prefix + "Widget.ProjectApiKey";
    private const string KeyWidgetVersion = Prefix + "Widget.Version";
    private const string KeyWidgetBotConfigId = Prefix + "Widget.BotConfigId";

    public Ai12zSettingsStore(
        IKeyValueService kv,
        IDataProtectionProvider dataProtectionProvider,
        ILogger<Ai12zSettingsStore> logger)
    {
        _kv = kv;
        // The purpose string is part of the key derivation — changing it
        // invalidates all previously protected values. Keep it stable.
        _protector = dataProtectionProvider.CreateProtector("Ai12z.Umbraco.Widgets.Settings.v1");
        _logger = logger;
    }

    public Ai12zSettings Get()
    {
        return new Ai12zSettings
        {
            SyncEndpoint = _kv.GetValue(KeySyncEndpoint) ?? string.Empty,
            SyncConnectorApiKey = Unprotect(_kv.GetValue(KeySyncConnectorApiKey)),
            SyncEnabled = ParseNullableBool(_kv.GetValue(KeySyncEnabled)),
            WidgetEnabled = ParseNullableBool(_kv.GetValue(KeyWidgetEnabled)),
            WidgetProjectApiKey = Unprotect(_kv.GetValue(KeyWidgetProjectApiKey)),
            WidgetVersion = _kv.GetValue(KeyWidgetVersion) ?? string.Empty,
            WidgetBotConfigId = _kv.GetValue(KeyWidgetBotConfigId) ?? string.Empty,
        };
    }

    public void Save(Ai12zSettings settings)
    {
        // Empty-string writes are kept (not deleted) so the override layer
        // can express "explicitly clear this setting", which is different
        // from "fall through to appsettings". The options configurator
        // treats empty strings as "no override" to match Kentico's pattern.
        _kv.SetValue(KeySyncEndpoint, settings.SyncEndpoint ?? string.Empty);
        _kv.SetValue(KeySyncConnectorApiKey, Protect(settings.SyncConnectorApiKey));
        _kv.SetValue(KeySyncEnabled, settings.SyncEnabled?.ToString() ?? string.Empty);
        _kv.SetValue(KeyWidgetEnabled, settings.WidgetEnabled?.ToString() ?? string.Empty);
        _kv.SetValue(KeyWidgetProjectApiKey, Protect(settings.WidgetProjectApiKey));
        _kv.SetValue(KeyWidgetVersion, settings.WidgetVersion ?? string.Empty);
        _kv.SetValue(KeyWidgetBotConfigId, settings.WidgetBotConfigId ?? string.Empty);
    }

    private string Protect(string? plaintext)
    {
        if (string.IsNullOrEmpty(plaintext)) return string.Empty;
        return _protector.Protect(plaintext);
    }

    private string Unprotect(string? protectedValue)
    {
        if (string.IsNullOrEmpty(protectedValue)) return string.Empty;
        try
        {
            return _protector.Unprotect(protectedValue);
        }
        catch (System.Security.Cryptography.CryptographicException ex)
        {
            // DataProtection key rotation, machine key change, or DB tamper —
            // any of these unprotect-fail. Log loudly and return empty so the
            // admin UI shows blank instead of crashing; the customer can
            // re-paste the key.
            _logger.LogWarning(ex, "ai12z settings: failed to unprotect a stored secret");
            return string.Empty;
        }
    }

    private static bool? ParseNullableBool(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        return bool.TryParse(raw, out var b) ? b : null;
    }
}
