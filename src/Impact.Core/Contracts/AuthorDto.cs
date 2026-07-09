namespace Impact.Core.Contracts;

/// <summary>Public representation of an author returned by this API.</summary>
public sealed record AuthorDto
{
    /// <summary>Stable identifier / slug, e.g. "boleslaw-prus".</summary>
    public required string Id { get; init; }

    public required string Name { get; init; }

    /// <summary>Catalog page for the author on wolnelektury.pl.</summary>
    public string? Url { get; init; }
}
