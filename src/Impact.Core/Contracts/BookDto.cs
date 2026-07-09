namespace Impact.Core.Contracts;

/// <summary>
/// Public representation of a book. Intentionally decoupled from the upstream
/// payload (which leaks fields like <c>full_sort_key</c>, <c>cover_color</c> and
/// <c>liked</c>) so the API's contract can evolve independently of the source.
/// </summary>
public sealed record BookDto
{
    /// <summary>Stable identifier / slug, e.g. "lalka-tom-pierwszy".</summary>
    public required string Id { get; init; }

    public required string Title { get; init; }

    /// <summary>
    /// A short text excerpt describing the work. WolneLektury exposes no dedicated
    /// description field, so this is derived from the book's fragment excerpt and
    /// is only populated when the detail record has been loaded.
    /// </summary>
    public string? Description { get; init; }

    /// <summary>Catalog page for the book on wolnelektury.pl.</summary>
    public required string Url { get; init; }

    /// <summary>Thumbnail cover image URL.</summary>
    public string? Thumbnail { get; init; }

    public required IReadOnlyList<AuthorDto> Authors { get; init; }

    // Extra taxonomy fields — useful to clients and transparent about the filters
    // this API supports. Not required, but cheap and informative.
    public string? Kind { get; init; }

    public string? Genre { get; init; }

    public string? Epoch { get; init; }
}
