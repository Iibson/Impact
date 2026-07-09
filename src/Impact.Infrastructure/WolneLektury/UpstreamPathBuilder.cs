namespace Impact.Infrastructure.WolneLektury;

/// <summary>
/// Builds relative upstream paths, delegating filtering to the WolneLektury API
/// via its nestable URL segments (e.g. <c>authors/{a}/epochs/{e}/genres/{g}/kinds/{k}/books/</c>).
/// Doing the filtering upstream keeps payloads small and the result authoritative,
/// rather than over-fetching and filtering locally.
/// </summary>
public static class UpstreamPathBuilder
{
    public static string Books(string? author = null, string? epoch = null, string? genre = null, string? kind = null)
    {
        var segments = new List<string>();

        if (!string.IsNullOrWhiteSpace(author))
        {
            segments.Add("authors");
            segments.Add(Escape(author));
        }

        if (!string.IsNullOrWhiteSpace(epoch))
        {
            segments.Add("epochs");
            segments.Add(Escape(epoch));
        }

        if (!string.IsNullOrWhiteSpace(genre))
        {
            segments.Add("genres");
            segments.Add(Escape(genre));
        }

        if (!string.IsNullOrWhiteSpace(kind))
        {
            segments.Add("kinds");
            segments.Add(Escape(kind));
        }

        segments.Add("books");

        return $"api/{string.Join('/', segments)}/?format=json";
    }

    public static string BookDetail(string slug) =>
        $"api/books/{Escape(slug)}/?format=json";

    public static string Authors() => "api/authors/?format=json";

    private static string Escape(string value) => Uri.EscapeDataString(value.Trim());
}
