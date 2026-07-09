using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace Impact.Infrastructure.WolneLektury;

/// <summary>
/// Typed <see cref="HttpClient"/> wrapper over the WolneLektury API. Resilience
/// (timeout, retry, circuit breaker) is attached at registration time via the
/// standard resilience handler, keeping this class focused on request shaping
/// and deserialization.
/// </summary>
public sealed class WolneLekturyClient : IWolneLekturyClient
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly HttpClient _http;
    private readonly ILogger<WolneLekturyClient> _logger;

    public WolneLekturyClient(HttpClient http, ILogger<WolneLekturyClient> logger)
    {
        _http = http;
        _logger = logger;
    }

    public async Task<IReadOnlyList<UpstreamBook>> GetBooksAsync(
        string? author = null,
        string? epoch = null,
        string? genre = null,
        string? kind = null,
        CancellationToken ct = default)
    {
        var path = UpstreamPathBuilder.Books(author, epoch, genre, kind);
        return await GetListOrEmptyAsync<UpstreamBook>(path, ct);
    }

    public async Task<UpstreamBookDetail?> GetBookAsync(string slug, CancellationToken ct = default)
    {
        var path = UpstreamPathBuilder.BookDetail(slug);
        using var response = await _http.GetAsync(path, ct);

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<UpstreamBookDetail>(JsonOptions, ct);
    }

    public Task<IReadOnlyList<UpstreamRef>> GetAuthorsAsync(CancellationToken ct = default) =>
        GetListOrEmptyAsync<UpstreamRef>(UpstreamPathBuilder.Authors(), ct);

    /// <summary>
    /// Fetches a JSON array. A 404 (e.g. an unknown filter combination) is treated
    /// as an empty collection rather than an error, so filters never 500 the API.
    /// </summary>
    private async Task<IReadOnlyList<T>> GetListOrEmptyAsync<T>(string path, CancellationToken ct)
    {
        using var response = await _http.GetAsync(path, ct);

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            _logger.LogInformation("Upstream returned 404 for {Path}; treating as empty.", path);
            return [];
        }

        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<List<T>>(JsonOptions, ct);
        return result ?? [];
    }
}
