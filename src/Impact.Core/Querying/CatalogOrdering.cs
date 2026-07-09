using Impact.Core.Contracts;

namespace Impact.Core.Querying;

/// <summary>
/// Pure, in-memory ordering for catalog collections. Upstream provides no sort
/// parameters, so ordering is applied here. Comparisons are culture-aware and
/// case-insensitive so Polish titles/names sort naturally.
/// </summary>
public static class CatalogOrdering
{
    private static readonly StringComparer TextComparer =
        StringComparer.Create(System.Globalization.CultureInfo.GetCultureInfo("pl-PL"), ignoreCase: true);

    public static IReadOnlyList<BookDto> OrderBooks(
        this IEnumerable<BookDto> books,
        BookSortField sortBy,
        SortDirection direction)
    {
        Func<BookDto, string> key = sortBy switch
        {
            BookSortField.Author => b => b.Authors.Count > 0 ? b.Authors[0].Name : string.Empty,
            BookSortField.Epoch => b => b.Epoch ?? string.Empty,
            _ => b => b.Title,
        };

        var ordered = direction == SortDirection.Descending
            ? books.OrderByDescending(key, TextComparer)
            : books.OrderBy(key, TextComparer);

        // Secondary key keeps ordering stable and deterministic across pages.
        return ordered.ThenBy(b => b.Id, StringComparer.Ordinal).ToArray();
    }

    public static IReadOnlyList<AuthorDto> OrderAuthors(
        this IEnumerable<AuthorDto> authors,
        AuthorSortField sortBy,
        SortDirection direction)
    {
        Func<AuthorDto, string> key = sortBy switch
        {
            _ => a => a.Name,
        };

        var ordered = direction == SortDirection.Descending
            ? authors.OrderByDescending(key, TextComparer)
            : authors.OrderBy(key, TextComparer);

        return ordered.ThenBy(a => a.Id, StringComparer.Ordinal).ToArray();
    }
}
