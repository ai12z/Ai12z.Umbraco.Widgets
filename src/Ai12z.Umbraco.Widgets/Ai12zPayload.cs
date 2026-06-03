using System.Text.Json.Serialization;

namespace Ai12z.Umbraco.Widgets;

/// <summary>
/// Body shape sent to the ai12z connector ingestion endpoint. Mirrors the
/// Umbraco webhook event body (PascalCase) so the LambdaService Umbraco
/// connector normalizer can process bulk-sync items and webhook events
/// through one code path.
/// </summary>
public class Ai12zPayload
{
    /// <summary>Content key (Guid as string). Same identifier Umbraco webhook events emit.</summary>
    [JsonPropertyName("Id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("Name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("ContentType")]
    public string ContentType { get; set; } = string.Empty;

    [JsonPropertyName("Route")]
    public Ai12zRoute Route { get; set; } = new();

    /// <summary>
    /// Property alias → text value. Lambda's <c>collectText</c> recursively
    /// extracts text from this dict, so a flat <c>Dictionary&lt;string, string&gt;</c>
    /// is enough for v1 — block/grid/nested-content extraction can be
    /// deepened later without changing the wire shape.
    /// </summary>
    [JsonPropertyName("Properties")]
    public Dictionary<string, string> Properties { get; set; } = new();

    /// <summary>Variant culture (e.g. "en-US"). Empty for invariant content.</summary>
    [JsonPropertyName("Culture")]
    public string Culture { get; set; } = string.Empty;
}

public class Ai12zRoute
{
    [JsonPropertyName("Path")]
    public string Path { get; set; } = string.Empty;

    [JsonPropertyName("StartItem")]
    public Ai12zStartItem StartItem { get; set; } = new();
}

public class Ai12zStartItem
{
    [JsonPropertyName("Id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("Path")]
    public string Path { get; set; } = string.Empty;
}
