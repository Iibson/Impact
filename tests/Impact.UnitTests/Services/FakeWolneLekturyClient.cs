using Impact.Infrastructure.WolneLektury;

namespace Impact.UnitTests.Services;

/// <summary>
/// In-memory upstream stand-in that records how often each operation is invoked,
/// so tests can assert caching and enrichment call-counts.
/// </summary>
internal sealed class FakeWolneLekturyClient : IWolneLekturyClient
{
    private readonly IReadOnlyList<UpstreamBook> _books;

    public FakeWolneLekturyClient(IReadOnlyList<UpstreamBook> books) => _books = books;

    public int BookListCalls { get; private set; }

    public int DetailCalls { get; private set; }

    public int AuthorListCalls { get; private set; }

    public Task<IReadOnlyList<UpstreamBook>> GetBooksAsync(
        string? author = null, string? epoch = null, string? genre = null, string? kind = null,
        CancellationToken ct = default)
    {
        BookListCalls++;
        return Task.FromResult(_books);
    }

    public Task<UpstreamBookDetail?> GetBookAsync(string slug, CancellationToken ct = default)
    {
        DetailCalls++;
        var match = _books.FirstOrDefault(b => b.Slug == slug);
        if (match is null)
        {
            return Task.FromResult<UpstreamBookDetail?>(null);
        }

        return Task.FromResult<UpstreamBookDetail?>(new UpstreamBookDetail
        {
            Title = match.Title,
            Url = match.Url,
            FragmentData = new UpstreamFragment { Html = $"<p>Excerpt of {match.Title}</p>" },
            Authors = [new UpstreamRef { Name = match.Author ?? "", Slug = match.Slug }],
        });
    }

    public Task<IReadOnlyList<UpstreamRef>> GetAuthorsAsync(CancellationToken ct = default)
    {
        AuthorListCalls++;
        return Task.FromResult<IReadOnlyList<UpstreamRef>>([]);
    }
}
