using Impact.Core.Querying;

namespace Impact.Api.Querying;

/// <summary>
/// Parses user-friendly query-string values ("title", "asc") into strongly typed
/// enums. Invalid values fail explicitly so the controller can return a 400 with
/// a helpful message rather than silently ignoring the input.
/// </summary>
public static class ListQueryParsing
{
    public static bool TryParseBookSort(string? value, out BookSortField field, out string? error)
    {
        field = BookSortField.Title;
        error = null;

        if (string.IsNullOrWhiteSpace(value))
        {
            return true;
        }

        switch (value.Trim().ToLowerInvariant())
        {
            case "title": field = BookSortField.Title; return true;
            case "author": field = BookSortField.Author; return true;
            case "epoch": field = BookSortField.Epoch; return true;
            default:
                error = $"Unknown sort '{value}'. Allowed values: title, author, epoch.";
                return false;
        }
    }

    public static bool TryParseAuthorSort(string? value, out AuthorSortField field, out string? error)
    {
        field = AuthorSortField.Name;
        error = null;

        if (string.IsNullOrWhiteSpace(value))
        {
            return true;
        }

        if (string.Equals(value.Trim(), "name", StringComparison.OrdinalIgnoreCase))
        {
            field = AuthorSortField.Name;
            return true;
        }

        error = $"Unknown sort '{value}'. Allowed values: name.";
        return false;
    }

    public static bool TryParseDirection(string? value, out SortDirection direction, out string? error)
    {
        direction = SortDirection.Ascending;
        error = null;

        if (string.IsNullOrWhiteSpace(value))
        {
            return true;
        }

        switch (value.Trim().ToLowerInvariant())
        {
            case "asc" or "ascending": direction = SortDirection.Ascending; return true;
            case "desc" or "descending": direction = SortDirection.Descending; return true;
            default:
                error = $"Unknown order '{value}'. Allowed values: asc, desc.";
                return false;
        }
    }
}
