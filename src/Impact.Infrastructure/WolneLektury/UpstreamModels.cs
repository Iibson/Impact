using System.Text.Json.Serialization;

namespace Impact.Infrastructure.WolneLektury;

// Internal deserialization shapes mirroring the WolneLektury JSON exactly.
// These never leave the Infrastructure layer — they are mapped to public DTOs.

/// <summary>A book as it appears in a list response (no description).</summary>
public sealed record UpstreamBook
{
    [JsonPropertyName("slug")] public string Slug { get; init; } = string.Empty;
    [JsonPropertyName("title")] public string Title { get; init; } = string.Empty;
    [JsonPropertyName("url")] public string? Url { get; init; }
    [JsonPropertyName("author")] public string? Author { get; init; }
    [JsonPropertyName("kind")] public string? Kind { get; init; }
    [JsonPropertyName("genre")] public string? Genre { get; init; }
    [JsonPropertyName("epoch")] public string? Epoch { get; init; }
    [JsonPropertyName("cover_thumb")] public string? CoverThumb { get; init; }
    [JsonPropertyName("simple_thumb")] public string? SimpleThumb { get; init; }
}

/// <summary>A taxonomy or author reference: { name, slug, url, href }.</summary>
public sealed record UpstreamRef
{
    [JsonPropertyName("name")] public string Name { get; init; } = string.Empty;
    [JsonPropertyName("slug")] public string Slug { get; init; } = string.Empty;
    [JsonPropertyName("url")] public string? Url { get; init; }
    [JsonPropertyName("href")] public string? Href { get; init; }
}

/// <summary>The short excerpt WolneLektury exposes in place of a description.</summary>
public sealed record UpstreamFragment
{
    [JsonPropertyName("title")] public string? Title { get; init; }
    [JsonPropertyName("html")] public string? Html { get; init; }
}

/// <summary>A single book's full detail record. Note: no top-level slug.</summary>
public sealed record UpstreamBookDetail
{
    [JsonPropertyName("title")] public string Title { get; init; } = string.Empty;
    [JsonPropertyName("url")] public string? Url { get; init; }
    [JsonPropertyName("authors")] public IReadOnlyList<UpstreamRef> Authors { get; init; } = [];
    [JsonPropertyName("epochs")] public IReadOnlyList<UpstreamRef> Epochs { get; init; } = [];
    [JsonPropertyName("genres")] public IReadOnlyList<UpstreamRef> Genres { get; init; } = [];
    [JsonPropertyName("kinds")] public IReadOnlyList<UpstreamRef> Kinds { get; init; } = [];
    [JsonPropertyName("fragment_data")] public UpstreamFragment? FragmentData { get; init; }
    [JsonPropertyName("cover_thumb")] public string? CoverThumb { get; init; }
    [JsonPropertyName("simple_thumb")] public string? SimpleThumb { get; init; }
}
