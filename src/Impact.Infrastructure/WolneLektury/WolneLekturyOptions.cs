using System.ComponentModel.DataAnnotations;

namespace Impact.Infrastructure.WolneLektury;

/// <summary>
/// Bindable configuration for the upstream integration. Surfaced under the
/// "WolneLektury" section so tuning (cache TTLs, timeouts, base URL) needs no
/// code change and tests can point the client at a mock server.
/// </summary>
public sealed class WolneLekturyOptions
{
    public const string SectionName = "WolneLektury";

    /// <summary>Base address of the upstream API.</summary>
    [Required]
    public string BaseUrl { get; set; } = "https://wolnelektury.pl/";

    /// <summary>Base address used to absolutize relative media (cover) paths.</summary>
    [Required]
    public string MediaBaseUrl { get; set; } = "https://wolnelektury.pl/media/";

    /// <summary>Per-request timeout for a single upstream call.</summary>
    public TimeSpan RequestTimeout { get; set; } = TimeSpan.FromSeconds(15);

    /// <summary>How long a fetched list of books/authors stays cached.</summary>
    public TimeSpan ListCacheTtl { get; set; } = TimeSpan.FromMinutes(10);

    /// <summary>How long a single book's detail stays cached.</summary>
    public TimeSpan DetailCacheTtl { get; set; } = TimeSpan.FromMinutes(30);

    /// <summary>
    /// Whether list endpoints enrich each returned book with its description
    /// (requires one cached detail call per book on the page). Enabled by default
    /// to satisfy the response contract; can be disabled for lowest latency.
    /// </summary>
    public bool EnrichListDescriptions { get; set; } = true;

    /// <summary>Max concurrent upstream detail calls when enriching a page.</summary>
    [Range(1, 32)]
    public int EnrichmentConcurrency { get; set; } = 8;
}
