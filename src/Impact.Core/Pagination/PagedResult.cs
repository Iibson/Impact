namespace Impact.Core.Pagination;

/// <summary>
/// A single page of results plus the metadata a client needs to navigate the
/// collection. Serialized as the envelope of every list endpoint.
/// </summary>
public sealed record PagedResult<T>
{
    public required IReadOnlyList<T> Items { get; init; }

    public required int Page { get; init; }

    public required int PageSize { get; init; }

    public required int TotalItems { get; init; }

    public int TotalPages => PageSize == 0
        ? 0
        : (int)Math.Ceiling(TotalItems / (double)PageSize);

    public bool HasPrevious => Page > 1;

    public bool HasNext => Page < TotalPages;

    public static PagedResult<T> Empty(PageRequest page) => new()
    {
        Items = [],
        Page = page.Page,
        PageSize = page.PageSize,
        TotalItems = 0,
    };
}

/// <summary>
/// Pure, allocation-light paging over an already-materialized collection.
/// Upstream returns everything at once, so this is where "page N of size S" is
/// actually enforced. Kept dependency-free so it is trivially unit-testable.
/// </summary>
public static class PagedResultExtensions
{
    public static PagedResult<T> ToPagedResult<T>(this IReadOnlyList<T> source, PageRequest page)
    {
        ArgumentNullException.ThrowIfNull(source);

        var items = source
            .Skip(page.Skip)
            .Take(page.PageSize)
            .ToArray();

        return new PagedResult<T>
        {
            Items = items,
            Page = page.Page,
            PageSize = page.PageSize,
            TotalItems = source.Count,
        };
    }

    /// <summary>Projects each item of a page while preserving paging metadata.</summary>
    public static PagedResult<TOut> Map<TIn, TOut>(
        this PagedResult<TIn> source,
        Func<TIn, TOut> selector)
    {
        return new PagedResult<TOut>
        {
            Items = source.Items.Select(selector).ToArray(),
            Page = source.Page,
            PageSize = source.PageSize,
            TotalItems = source.TotalItems,
        };
    }
}
