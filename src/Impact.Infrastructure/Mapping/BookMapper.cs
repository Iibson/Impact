using Impact.Core.Contracts;
using Impact.Infrastructure.WolneLektury;

namespace Impact.Infrastructure.Mapping;

/// <summary>
/// Translates upstream shapes into the API's public DTOs. The single place that
/// knows about upstream field quirks (relative cover paths, single-vs-array
/// taxonomy, HTML fragments), keeping that knowledge out of the services.
/// </summary>
public sealed class BookMapper
{
    private readonly Uri _mediaBase;

    public BookMapper(WolneLekturyOptions options)
    {
        _mediaBase = new Uri(options.MediaBaseUrl, UriKind.Absolute);
    }

    /// <summary>Maps a list item. Description is absent until the detail is loaded.</summary>
    public BookDto ToDto(UpstreamBook book) => new()
    {
        Id = book.Slug,
        Title = Clean(book.Title),
        Description = null,
        Url = book.Url ?? string.Empty,
        Thumbnail = ResolveThumbnail(book.SimpleThumb, book.CoverThumb),
        Kind = book.Kind,
        Genre = book.Genre,
        Epoch = book.Epoch,
        Authors = SplitAuthors(book.Author),
    };

    /// <summary>Maps a full detail record (with description) for a known slug.</summary>
    public BookDto ToDto(string slug, UpstreamBookDetail detail) => new()
    {
        Id = slug,
        Title = Clean(detail.Title),
        Description = HtmlText.ToPlainText(detail.FragmentData?.Html),
        Url = detail.Url ?? string.Empty,
        Thumbnail = ResolveThumbnail(detail.SimpleThumb, detail.CoverThumb),
        Kind = FirstName(detail.Kinds),
        Genre = FirstName(detail.Genres),
        Epoch = FirstName(detail.Epochs),
        Authors = detail.Authors.Count > 0
            ? detail.Authors.Select(ToAuthorDto).ToArray()
            : [],
    };

    public static AuthorDto ToAuthorDto(UpstreamRef reference) => new()
    {
        Id = reference.Slug,
        Name = Clean(reference.Name),
        Url = reference.Url,
    };

    /// <summary>
    /// Upstream text fields occasionally carry leading/trailing whitespace and
    /// stray newlines (e.g. a title rendered as "\nHerman i Dorota"), which also
    /// corrupts ordering. Normalize once, at the boundary.
    /// </summary>
    private static string Clean(string? value) =>
        string.IsNullOrWhiteSpace(value)
            ? string.Empty
            : System.Text.RegularExpressions.Regex.Replace(value.Trim(), @"\s+", " ");

    /// <summary>Returns the detail description onto an already-mapped list DTO.</summary>
    public static BookDto WithDescription(BookDto book, string? description) =>
        book with { Description = description };

    private string? ResolveThumbnail(string? simpleThumb, string? coverThumb)
    {
        // simple_thumb is already absolute; cover_thumb is relative to the media root.
        if (!string.IsNullOrWhiteSpace(simpleThumb))
        {
            return simpleThumb;
        }

        if (string.IsNullOrWhiteSpace(coverThumb))
        {
            return null;
        }

        return Uri.TryCreate(coverThumb, UriKind.Absolute, out var abs)
            ? abs.ToString()
            : new Uri(_mediaBase, coverThumb).ToString();
    }

    private static string? FirstName(IReadOnlyList<UpstreamRef> refs) =>
        refs.Count > 0 ? refs[0].Name : null;

    /// <summary>
    /// The list endpoint collapses authors into a single comma-separated string
    /// (with no slugs). We surface names; the detail endpoint carries real slugs.
    /// </summary>
    private static IReadOnlyList<AuthorDto> SplitAuthors(string? author)
    {
        if (string.IsNullOrWhiteSpace(author))
        {
            return [];
        }

        return author
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(Clean)
            .Where(name => name.Length > 0)
            .Select(name => new AuthorDto { Id = Slugify(name), Name = name })
            .ToArray();
    }

    private static string Slugify(string name) =>
        name.ToLowerInvariant().Replace(' ', '-');
}
