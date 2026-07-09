using System.Text.Json;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;
using WireMock.Server;

namespace Impact.IntegrationTests.Infrastructure;

/// <summary>
/// Configures a WireMock server to impersonate the WolneLektury API, returning
/// payloads shaped exactly like the real service (flat, unpaginated arrays).
/// </summary>
internal static class UpstreamStubs
{
    public static void StubCatalog(WireMockServer server, int bookCount)
    {
        var books = Enumerable.Range(1, bookCount)
            .Select(i => new
            {
                slug = $"book-{i:D3}",
                title = $"Title {i:D3}",
                url = $"https://wolnelektury.pl/katalog/lektura/book-{i:D3}/",
                author = "Test Author",
                kind = "Epika",
                genre = "PowieĹ›Ä‡",
                epoch = "Pozytywizm",
                cover_thumb = $"book/cover_thumb/book-{i:D3}.jpg",
                simple_thumb = $"https://wolnelektury.pl/media/book/cover_api_thumb/book-{i:D3}.jpg",
            })
            .ToArray();

        // Full list
        server
            .Given(Request.Create().WithPath("/api/books/").UsingGet())
            .RespondWith(Json(books));

        // Per-book detail (one stub per slug)
        foreach (var book in books)
        {
            var detail = new
            {
                title = book.title,
                url = book.url,
                authors = new[] { new { name = "Test Author", slug = "test-author", url = "https://wolnelektury.pl/katalog/autor/test-author/" } },
                epochs = new[] { new { name = "Pozytywizm", slug = "pozytywizm" } },
                genres = new[] { new { name = "Powieść", slug = "powiesc" } },
                kinds = new[] { new { name = "Epika", slug = "epika" } },
                fragment_data = new { title = book.title, html = $"<p>Excerpt of {book.title}</p>" },
                cover_thumb = book.cover_thumb,
                simple_thumb = book.simple_thumb,
            };

            server
                .Given(Request.Create().WithPath($"/api/books/{book.slug}/").UsingGet())
                .RespondWith(Json(detail));
        }

        // Filtered path used by a filter test: epoch=pozytywizm returns the first 3 books.
        server
            .Given(Request.Create().WithPath("/api/epochs/pozytywizm/books/").UsingGet())
            .RespondWith(Json(books.Take(3).ToArray()));

        // Books by author
        server
            .Given(Request.Create().WithPath("/api/authors/test-author/books/").UsingGet())
            .RespondWith(Json(books.Take(2).ToArray()));
    }

    public static void StubAuthors(WireMockServer server)
    {
        var authors = new[]
        {
            new { name = "Zofia Nałkowska", slug = "zofia-nalkowska", url = "https://wolnelektury.pl/katalog/autor/zofia-nalkowska/" },
            new { name = "Adam Mickiewicz", slug = "adam-mickiewicz", url = "https://wolnelektury.pl/katalog/autor/adam-mickiewicz/" },
            new { name = "Bolesław Prus", slug = "boleslaw-prus", url = "https://wolnelektury.pl/katalog/autor/boleslaw-prus/" },
        };

        server
            .Given(Request.Create().WithPath("/api/authors/").UsingGet())
            .RespondWith(Json(authors));
    }

    private static IResponseBuilder Json(object payload) =>
        Response.Create()
            .WithStatusCode(200)
            .WithHeader("Content-Type", "application/json; charset=utf-8")
            .WithBody(JsonSerializer.Serialize(payload));
}
