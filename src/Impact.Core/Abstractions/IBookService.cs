using Impact.Core.Contracts;
using Impact.Core.Pagination;
using Impact.Core.Querying;

namespace Impact.Core.Abstractions;

/// <summary>
/// Application-facing catalog of books. Implementations are responsible for
/// sourcing data (e.g. from the upstream WolneLektury API), caching, filtering,
/// ordering and paging.
/// </summary>
public interface IBookService
{
    Task<PagedResult<BookDto>> GetBooksAsync(BookQuery query, CancellationToken ct = default);

    /// <summary>Returns a single book by slug, or <c>null</c> if it does not exist.</summary>
    Task<BookDto?> GetBookByIdAsync(string id, CancellationToken ct = default);

    Task<PagedResult<BookDto>> GetBooksByAuthorAsync(
        string authorId,
        BookQuery query,
        CancellationToken ct = default);
}
