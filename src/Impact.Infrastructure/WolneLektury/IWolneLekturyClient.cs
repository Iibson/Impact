namespace Impact.Infrastructure.WolneLektury;

/// <summary>
/// Thin, cache-agnostic gateway to the raw WolneLektury API. Returns upstream
/// shapes; callers (the cached services) are responsible for caching and mapping.
/// </summary>
public interface IWolneLekturyClient
{
    Task<IReadOnlyList<UpstreamBook>> GetBooksAsync(
        string? author = null,
        string? epoch = null,
        string? genre = null,
        string? kind = null,
        CancellationToken ct = default);

    /// <summary>Returns a book's detail, or <c>null</c> if upstream responds 404.</summary>
    Task<UpstreamBookDetail?> GetBookAsync(string slug, CancellationToken ct = default);

    Task<IReadOnlyList<UpstreamRef>> GetAuthorsAsync(CancellationToken ct = default);
}
