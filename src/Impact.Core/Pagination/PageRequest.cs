namespace Impact.Core.Pagination;

/// <summary>
/// A validated pagination request. The upstream WolneLektury API returns flat,
/// unpaginated arrays, so paging is applied entirely within this application.
/// </summary>
public sealed record PageRequest
{
    public const int DefaultPage = 1;
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;

    private PageRequest(int page, int pageSize)
    {
        Page = page;
        PageSize = pageSize;
    }

    public int Page { get; }

    public int PageSize { get; }

    /// <summary>Number of items to skip to reach the requested page.</summary>
    public int Skip => (Page - 1) * PageSize;

    /// <summary>
    /// Creates a <see cref="PageRequest"/>, coercing out-of-range values to safe
    /// bounds rather than throwing, so a stray query string never 500s the API.
    /// </summary>
    public static PageRequest Create(int? page, int? pageSize)
    {
        var safePage = page is null or < 1 ? DefaultPage : page.Value;
        var safeSize = pageSize switch
        {
            null or < 1 => DefaultPageSize,
            > MaxPageSize => MaxPageSize,
            _ => pageSize.Value,
        };

        return new PageRequest(safePage, safeSize);
    }
}
