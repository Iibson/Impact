using Impact.Core.Pagination;

namespace Impact.Core.Querying;

/// <summary>
/// Everything needed to answer a "list books" request: optional filters, an
/// ordering, and a page. Filters mirror the upstream taxonomy (kind/genre/epoch)
/// which the upstream API can pre-filter for us via its URL segments.
/// </summary>
public sealed record BookQuery
{
    public string? Kind { get; init; }

    public string? Genre { get; init; }

    public string? Epoch { get; init; }

    public BookSortField SortBy { get; init; } = BookSortField.Title;

    public SortDirection Direction { get; init; } = SortDirection.Ascending;

    public required PageRequest Page { get; init; }
}
