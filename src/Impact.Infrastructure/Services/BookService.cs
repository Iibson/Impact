using Impact.Core.Abstractions;
using Impact.Core.Contracts;
using Impact.Core.Pagination;
using Impact.Core.Querying;
using Impact.Infrastructure.Mapping;
using Impact.Infrastructure.WolneLektury;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Options;

namespace Impact.Infrastructure.Services;

/// <summary>
/// The book catalog: turns the "dumb" upstream API into a fast, filterable,
/// sortable, paged one. Upstream results are cached, so filtering/sorting/paging
/// run against memory. Description enrichment is deferred until <em>after</em>
/// paging, so at most one page's worth of detail calls are ever made.
/// </summary>
public sealed class BookService : IBookService
{
    private readonly IWolneLekturyClient _client;
    private readonly HybridCache _cache;
    private readonly BookMapper _mapper;
    private readonly WolneLekturyOptions _options;

    public BookService(
        IWolneLekturyClient client,
        HybridCache cache,
        BookMapper mapper,
        IOptions<WolneLekturyOptions> options)
    {
        _client = client;
        _cache = cache;
        _mapper = mapper;
        _options = options.Value;
    }

    public Task<PagedResult<BookDto>> GetBooksAsync(BookQuery query, CancellationToken ct = default) =>
        GetBooksInternalAsync(author: null, query, ct);

    public Task<PagedResult<BookDto>> GetBooksByAuthorAsync(
        string authorId,
        BookQuery query,
        CancellationToken ct = default) =>
        GetBooksInternalAsync(authorId, query, ct);

    public async Task<BookDto?> GetBookByIdAsync(string id, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            return null;
        }

        var cached = await GetDetailAsync(id, ct);
        return cached.Found ? _mapper.ToDto(id, cached.Detail!) : null;
    }

    private async Task<PagedResult<BookDto>> GetBooksInternalAsync(
        string? author,
        BookQuery query,
        CancellationToken ct)
    {
        var upstream = await GetBookListAsync(author, query, ct);

        // Map -> order -> page. All cheap and in-memory against cached data.
        var mapped = upstream.Select(_mapper.ToDto).ToArray();
        var ordered = mapped.OrderBooks(query.SortBy, query.Direction);
        var page = ordered.ToPagedResult(query.Page);

        return _options.EnrichListDescriptions
            ? await EnrichDescriptionsAsync(page, ct)
            : page;
    }

    private async Task<IReadOnlyList<UpstreamBook>> GetBookListAsync(
        string? author,
        BookQuery query,
        CancellationToken ct)
    {
        var key = CacheKeys.BookList(author, query.Epoch, query.Genre, query.Kind);
        return await _cache.GetOrCreateAsync(
            key,
            (Client: _client, author, query),
            static (state, token) => new ValueTask<IReadOnlyList<UpstreamBook>>(
                state.Client.GetBooksAsync(state.author, state.query.Epoch, state.query.Genre, state.query.Kind, token)),
            ListEntryOptions(),
            cancellationToken: ct);
    }

    /// <summary>
    /// Fills in the description for only the books on the returned page, fetching
    /// their details concurrently (bounded) and reusing the per-book detail cache.
    /// </summary>
    private async Task<PagedResult<BookDto>> EnrichDescriptionsAsync(
        PagedResult<BookDto> page,
        CancellationToken ct)
    {
        if (page.Items.Count == 0)
        {
            return page;
        }

        var descriptions = new Dictionary<string, string?>(StringComparer.Ordinal);
        var gate = new object();

        var parallelism = new ParallelOptions
        {
            MaxDegreeOfParallelism = _options.EnrichmentConcurrency,
            CancellationToken = ct,
        };

        await Parallel.ForEachAsync(page.Items, parallelism, async (book, token) =>
        {
            var cached = await GetDetailAsync(book.Id, token);
            var description = cached.Found
                ? HtmlText.ToPlainText(cached.Detail!.FragmentData?.Html)
                : null;

            lock (gate)
            {
                descriptions[book.Id] = description;
            }
        });

        var enriched = page.Items
            .Select(b => BookMapper.WithDescription(b, descriptions.GetValueOrDefault(b.Id)))
            .ToArray();

        return page with { Items = enriched };
    }

    private async Task<CachedDetail> GetDetailAsync(string slug, CancellationToken ct)
    {
        return await _cache.GetOrCreateAsync(
            CacheKeys.BookDetail(slug),
            (Client: _client, slug),
            static async (state, token) =>
            {
                var detail = await state.Client.GetBookAsync(state.slug, token);
                return new CachedDetail(detail is not null, detail);
            },
            DetailEntryOptions(),
            cancellationToken: ct);
    }

    private HybridCacheEntryOptions ListEntryOptions() => new()
    {
        Expiration = _options.ListCacheTtl,
        LocalCacheExpiration = _options.ListCacheTtl,
    };

    private HybridCacheEntryOptions DetailEntryOptions() => new()
    {
        Expiration = _options.DetailCacheTtl,
        LocalCacheExpiration = _options.DetailCacheTtl,
    };

    /// <summary>
    /// Cache envelope that also memoizes negative lookups (unknown slugs), so a
    /// bad id doesn't repeatedly hit upstream.
    /// </summary>
    public sealed record CachedDetail(bool Found, UpstreamBookDetail? Detail);
}
