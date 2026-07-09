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
/// The author catalog. Upstream returns all ~700 authors in one unpaginated,
/// unsorted array; this caches that once and serves ordered, paged slices.
/// </summary>
public sealed class AuthorService : IAuthorService
{
    private readonly IWolneLekturyClient _client;
    private readonly HybridCache _cache;
    private readonly WolneLekturyOptions _options;

    public AuthorService(
        IWolneLekturyClient client,
        HybridCache cache,
        IOptions<WolneLekturyOptions> options)
    {
        _client = client;
        _cache = cache;
        _options = options.Value;
    }

    public async Task<PagedResult<AuthorDto>> GetAuthorsAsync(
        AuthorQuery query,
        CancellationToken ct = default)
    {
        var upstream = await _cache.GetOrCreateAsync(
            CacheKeys.Authors,
            _client,
            static (client, token) => new ValueTask<IReadOnlyList<UpstreamRef>>(client.GetAuthorsAsync(token)),
            new HybridCacheEntryOptions
            {
                Expiration = _options.ListCacheTtl,
                LocalCacheExpiration = _options.ListCacheTtl,
            },
            cancellationToken: ct);

        var ordered = upstream
            .Select(BookMapper.ToAuthorDto)
            .OrderAuthors(query.SortBy, query.Direction);

        return ordered.ToPagedResult(query.Page);
    }
}
