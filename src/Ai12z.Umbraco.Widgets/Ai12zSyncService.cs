using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

using Microsoft.Extensions.Logging;

using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Web;
using Umbraco.Extensions;

namespace Ai12z.Umbraco.Widgets;

public interface IAi12zSyncService
{
    Task<Ai12zSyncResult> SyncAllAsync(
        Ai12zSyncFilter? filter = null,
        CancellationToken cancellationToken = default);
}

// Wire format pinned to PascalCase via [JsonPropertyName] so the portal sees
// stable field names regardless of host MVC serialization config (the
// framework default is camelCase). Matches the convention already used by
// Ai12zPayload — keep the two consistent.
public class Ai12zSyncResult
{
    [JsonPropertyName("TotalItems")]
    public int TotalItems { get; set; }

    [JsonPropertyName("Succeeded")]
    public int Succeeded { get; set; }

    [JsonPropertyName("Failed")]
    public int Failed { get; set; }

    [JsonPropertyName("Skipped")]
    public int Skipped { get; set; }

    [JsonPropertyName("Errors")]
    public List<string> Errors { get; set; } = new();
}

/// <summary>
/// Optional filters applied to the bulk sync. URL patterns are
/// comma-separated, glob-style (<c>*</c> matches anything), and tested
/// against the relative URL path (e.g. <c>/en/blog/my-post</c>).
/// Culture and content-type filters are comma-separated exact-match lists
/// — empty means "match every variant / every type".
/// </summary>
public class Ai12zSyncFilter
{
    public string? IncludeUrlPatterns { get; set; }
    public string? ExcludeUrlPatterns { get; set; }
    public string? IncludeCultures { get; set; }
    public string? IncludeContentTypes { get; set; }
}

/// <summary>
/// Iterates the Umbraco published cache and dispatches a webhook-shaped
/// payload for each variant via <see cref="IAi12zSender"/>. Mirrors the
/// Kentico <c>Ai12zSyncService</c> so the two connectors share telemetry
/// and result shapes.
/// </summary>
public class Ai12zSyncService : IAi12zSyncService
{
    // Throttle between sends so a large site doesn't saturate the
    // outbound HTTP client or the downstream Lambda + cyanml pipeline.
    // Matches the 50ms used by Kentico.
    private const int SendThrottleMs = 50;

    private readonly IUmbracoContextFactory _contextFactory;
    private readonly IAi12zSender _sender;
    private readonly ILogger<Ai12zSyncService> _logger;

    public Ai12zSyncService(
        IUmbracoContextFactory contextFactory,
        IAi12zSender sender,
        ILogger<Ai12zSyncService> logger)
    {
        _contextFactory = contextFactory;
        _sender = sender;
        _logger = logger;
    }

    public async Task<Ai12zSyncResult> SyncAllAsync(
        Ai12zSyncFilter? filter = null,
        CancellationToken cancellationToken = default)
    {
        var result = new Ai12zSyncResult();

        var includeRegexes = CompilePatterns(filter?.IncludeUrlPatterns);
        var excludeRegexes = CompilePatterns(filter?.ExcludeUrlPatterns);
        var cultureAllowlist = ParseAllowlist(filter?.IncludeCultures);
        var contentTypeAllowlist = ParseAllowlist(filter?.IncludeContentTypes);

        // Snapshot the published tree inside one Umbraco context, then
        // close it before doing async sends — IUmbracoContext is not
        // designed to be held across awaits.
        List<(IPublishedContent Content, string Culture)> targets;
        using (var ctxRef = _contextFactory.EnsureUmbracoContext())
        {
            var roots = ctxRef.UmbracoContext.Content?.GetAtRoot()?.ToList()
                ?? new List<IPublishedContent>();

            targets = new List<(IPublishedContent, string)>();
            foreach (var root in roots)
            {
                CollectVariants(root, targets, cultureAllowlist, contentTypeAllowlist);
            }
        }

        _logger.LogInformation(
            "ai12z sync starting: {Count} variant(s) discovered, urlInclude=[{UrlInc}] urlExclude=[{UrlExc}] cultures=[{Cultures}] contentTypes=[{Types}]",
            targets.Count,
            filter?.IncludeUrlPatterns ?? "",
            filter?.ExcludeUrlPatterns ?? "",
            filter?.IncludeCultures ?? "",
            filter?.IncludeContentTypes ?? "");

        foreach (var (content, culture) in targets)
        {
            cancellationToken.ThrowIfCancellationRequested();

            string url = Ai12zPayloadBuilder.ResolveUrl(content, culture);

            if (!MatchesFilters(url, includeRegexes, excludeRegexes))
            {
                result.Skipped++;
                continue;
            }

            result.TotalItems++;

            try
            {
                var payload = Ai12zPayloadBuilder.BuildPayload(content, culture, url);
                await _sender.SendAsync(payload, cancellationToken);
                result.Succeeded++;
                await Task.Delay(SendThrottleMs, cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                result.Failed++;
                result.Errors.Add($"{content.ContentType.Alias} Key={content.Key}: {ex.Message}");
                _logger.LogWarning(ex,
                    "ai12z sync failed for {Type} Key={Key} culture={Culture}",
                    content.ContentType.Alias, content.Key, culture);
            }
        }

        _logger.LogInformation(
            "ai12z sync complete: {Total} items, {Succeeded} succeeded, {Failed} failed, {Skipped} skipped",
            result.TotalItems, result.Succeeded, result.Failed, result.Skipped);

        return result;
    }

    /// <summary>
    /// Walks the content tree and yields every (content, culture) pair
    /// that passes the culture + content-type allowlists. Variant content
    /// emits one entry per published culture; invariant content emits a
    /// single entry with an empty culture string.
    ///
    /// Filtering is per-node, not per-subtree — a parent excluded by
    /// content type still has its children evaluated, since authors mix
    /// types in the same tree (e.g. a "Section" parent holding allowed
    /// "Article" children).
    /// </summary>
    private static void CollectVariants(
        IPublishedContent content,
        List<(IPublishedContent, string)> targets,
        HashSet<string>? cultureAllowlist,
        HashSet<string>? contentTypeAllowlist)
    {
        bool typeAllowed = contentTypeAllowlist is null
            || contentTypeAllowlist.Contains(content.ContentType.Alias);

        if (typeAllowed)
        {
            if (content.ContentType.VariesByCulture())
            {
                foreach (var culture in content.Cultures.Keys)
                {
                    if (!content.IsPublished(culture))
                    {
                        continue;
                    }
                    if (cultureAllowlist is not null && !cultureAllowlist.Contains(culture))
                    {
                        continue;
                    }
                    targets.Add((content, culture));
                }
            }
            else if (cultureAllowlist is null)
            {
                // Invariant content is sent only when no culture filter is
                // set — once the operator restricts cultures, they're
                // signalling "I want a localized subset", and emitting
                // invariant items into that would be surprising.
                targets.Add((content, string.Empty));
            }
        }

        foreach (var child in content.Children ?? Enumerable.Empty<IPublishedContent>())
        {
            CollectVariants(child, targets, cultureAllowlist, contentTypeAllowlist);
        }
    }

    /// <summary>
    /// Parses a comma-separated allowlist into a case-insensitive
    /// <see cref="HashSet{T}"/>. Returns <c>null</c> for an empty string —
    /// callers treat null as "match everything" so they can distinguish
    /// "no filter" from "empty filter set rejects everything".
    /// </summary>
    private static HashSet<string>? ParseAllowlist(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return null;
        }

        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var token in raw.Split(','))
        {
            var trimmed = token.Trim();
            if (trimmed.Length > 0)
            {
                set.Add(trimmed);
            }
        }
        return set.Count == 0 ? null : set;
    }

    private static bool MatchesFilters(
        string url,
        IReadOnlyList<Regex> includeRegexes,
        IReadOnlyList<Regex> excludeRegexes)
    {
        if (string.IsNullOrEmpty(url))
        {
            // Items without a routable URL still flow through so the
            // sync doesn't silently drop them — matches Kentico.
            return true;
        }

        if (includeRegexes.Count > 0 && !includeRegexes.Any(r => r.IsMatch(url)))
        {
            return false;
        }

        if (excludeRegexes.Count > 0 && excludeRegexes.Any(r => r.IsMatch(url)))
        {
            return false;
        }

        return true;
    }

    private static IReadOnlyList<Regex> CompilePatterns(string? patterns)
    {
        if (string.IsNullOrWhiteSpace(patterns))
        {
            return Array.Empty<Regex>();
        }

        var result = new List<Regex>();
        foreach (var raw in patterns.Split(','))
        {
            var pattern = raw.Trim();
            if (pattern.Length == 0)
            {
                continue;
            }

            // Glob to regex: escape everything, then turn \* back into .*
            var escaped = Regex.Escape(pattern).Replace("\\*", ".*");
            result.Add(new Regex($"^{escaped}$",
                RegexOptions.Compiled | RegexOptions.IgnoreCase));
        }

        return result;
    }
}
