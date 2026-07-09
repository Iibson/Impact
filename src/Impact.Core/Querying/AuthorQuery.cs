using Impact.Core.Pagination;

namespace Impact.Core.Querying;

public sealed record AuthorQuery
{
    public AuthorSortField SortBy { get; init; } = AuthorSortField.Name;

    public SortDirection Direction { get; init; } = SortDirection.Ascending;

    public required PageRequest Page { get; init; }
}
