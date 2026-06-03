using System.Collections;

using Umbraco.Cms.Core.Models.Blocks;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Routing;
using Umbraco.Extensions;

namespace Ai12z.Umbraco.Widgets;

/// <summary>
/// Shared payload extraction used by both <see cref="Ai12zSyncService"/>
/// (bulk sync) and <see cref="Ai12zContentEventHandler"/> (realtime
/// notifications). Keeping one implementation means BlockList / BlockGrid
/// flattening, URL resolution, and culture handling stay identical across
/// the two paths — divergence here would produce different vectors for the
/// same content depending on which route fired the ingest.
/// </summary>
internal static class Ai12zPayloadBuilder
{
    public static string ResolveUrl(IPublishedContent content, string culture)
    {
        try
        {
            // UrlMode.Default returns site-relative when the request host
            // matches, otherwise absolute. Notification + bulk paths both
            // run without an HTTP request, so this typically yields the
            // relative path Lambda's URL combiner expects.
            return content.Url(culture, UrlMode.Default) ?? string.Empty;
        }
        catch
        {
            // Url() throws on items without a published route. Fall through
            // to empty so filter logic / Lambda treat them consistently.
            return string.Empty;
        }
    }

    public static Ai12zPayload BuildPayload(
        IPublishedContent content,
        string culture,
        string url)
    {
        var properties = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var seenElements = new HashSet<Guid>();

        foreach (var prop in content.Properties)
        {
            object? value;
            try
            {
                value = string.IsNullOrEmpty(culture)
                    ? prop.GetValue()
                    : prop.GetValue(culture);
            }
            catch
            {
                // Property converters can throw on partially-published
                // variants. Skip rather than fail the whole item.
                continue;
            }

            if (value is null)
            {
                continue;
            }

            string text = FlattenValue(value, depth: 0, seenElements, culture);
            if (!string.IsNullOrWhiteSpace(text))
            {
                properties[prop.Alias] = text;
            }
        }

        return new Ai12zPayload
        {
            Id = content.Key.ToString(),
            Name = string.IsNullOrEmpty(culture)
                ? content.Name ?? string.Empty
                : (content.Name(culture) ?? content.Name ?? string.Empty),
            ContentType = content.ContentType.Alias,
            Culture = culture,
            Route = new Ai12zRoute
            {
                Path = url,
                StartItem = new Ai12zStartItem
                {
                    Id = content.Root()?.Key.ToString() ?? string.Empty,
                    Path = content.Root()?.Url(culture, UrlMode.Default) ?? string.Empty,
                },
            },
            Properties = properties,
        };
    }

    /// <summary>
    /// Recursively flattens a property value to a single text blob so the
    /// downstream Lambda → cyanml pipeline sees real content for
    /// BlockList / BlockGrid / NestedContent properties instead of the
    /// default <c>ToString()</c> output (which is just the type name).
    ///
    /// Strings are returned raw — Lambda's <c>collectText</c> strips HTML
    /// downstream, so we keep one canonical strip implementation rather
    /// than duplicating it on the CMS side.
    /// </summary>
    public static string FlattenValue(
        object value,
        int depth,
        HashSet<Guid> seen,
        string culture)
    {
        // 8 levels covers realistic block-in-block-in-block authoring
        // without letting a pathological / cyclic graph blow the stack.
        if (depth > 8)
        {
            return string.Empty;
        }

        switch (value)
        {
            case string s:
                return s;

            // Numerics, dates, guids and bools carry no semantic content
            // for retrieval — drop them to keep the embedding signal clean.
            case bool:
            case DateTime:
            case DateTimeOffset:
            case Guid:
            case sbyte:
            case byte:
            case short:
            case ushort:
            case int:
            case uint:
            case long:
            case ulong:
            case float:
            case double:
            case decimal:
                return string.Empty;

            // BlockList / BlockGrid: recurse into each block's content
            // element. Settings elements are skipped by design — they
            // hold author-only metadata (CSS classes, alignment, etc.).
            case BlockListModel blockList:
                return FlattenBlocks(
                    blockList.Select(b => b.Content),
                    depth, seen, culture);

            case BlockGridModel blockGrid:
                return FlattenBlocks(
                    blockGrid.Select(b => b.Content),
                    depth, seen, culture);

            // IPublishedContent inside a property is a picker reference
            // (Multinode Treepicker, Content Picker). The referenced page
            // already has its own vector entry, so descending here would
            // duplicate content across documents and skew retrieval.
            // Tested BEFORE IPublishedElement because IPublishedContent
            // extends it — otherwise the element branch would shadow it.
            case IPublishedContent:
                return string.Empty;

            case IPublishedElement element:
                return FlattenElement(element, depth, seen, culture);
        }

        // Generic enumerables (NestedContent legacy, link lists, tag
        // collections, etc.). Tested AFTER the typed cases so a more
        // specific match wins.
        if (value is IEnumerable enumerable && value is not string)
        {
            var parts = new List<string>();
            foreach (var item in enumerable)
            {
                if (item is null) continue;
                string sub = FlattenValue(item, depth + 1, seen, culture);
                if (!string.IsNullOrWhiteSpace(sub))
                {
                    parts.Add(sub);
                }
            }
            return string.Join(" ", parts);
        }

        // Fallback: ToString(). Skip values where ToString() returns the
        // type name (default Object.ToString()) — those are typed objects
        // we don't have a handler for, and the type name is noise.
        string? str = value.ToString();
        if (string.IsNullOrWhiteSpace(str))
        {
            return string.Empty;
        }
        if (string.Equals(str, value.GetType().ToString(), StringComparison.Ordinal) ||
            string.Equals(str, value.GetType().FullName, StringComparison.Ordinal))
        {
            return string.Empty;
        }
        return str;
    }

    private static string FlattenElement(
        IPublishedElement element,
        int depth,
        HashSet<Guid> seen,
        string culture)
    {
        if (!seen.Add(element.Key))
        {
            return string.Empty;
        }

        var parts = new List<string>();
        foreach (var prop in element.Properties)
        {
            object? value;
            try
            {
                value = string.IsNullOrEmpty(culture)
                    ? prop.GetValue()
                    : prop.GetValue(culture);
            }
            catch
            {
                continue;
            }

            if (value is null) continue;

            string sub = FlattenValue(value, depth + 1, seen, culture);
            if (!string.IsNullOrWhiteSpace(sub))
            {
                parts.Add(sub);
            }
        }
        return string.Join(" ", parts);
    }

    private static string FlattenBlocks(
        IEnumerable<IPublishedElement?> elements,
        int depth,
        HashSet<Guid> seen,
        string culture)
    {
        var parts = new List<string>();
        foreach (var el in elements)
        {
            if (el is null) continue;
            string sub = FlattenElement(el, depth + 1, seen, culture);
            if (!string.IsNullOrWhiteSpace(sub))
            {
                parts.Add(sub);
            }
        }
        return string.Join(" ", parts);
    }
}
