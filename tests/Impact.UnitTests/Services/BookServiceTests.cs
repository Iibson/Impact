using Impact.Core.Pagination;
using Impact.Core.Querying;
using Impact.Infrastructure.Mapping;
using Impact.Infrastructure.Services;
using Impact.Infrastructure.WolneLektury;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using MSOptions = Microsoft.Extensions.Options.Options;

namespace Impact.UnitTests.Services;

public class BookServiceTests
{
    private static readonly WolneLekturyOptions Options = new()
    {
        EnrichListDescriptions = true,
        EnrichmentConcurrency = 4,
    };

    private static IReadOnlyList<UpstreamBook> SampleBooks(int count) =>
        Enumerable.Range(1, count)
            .Select(i => new UpstreamBook
            {
                Slug = $"book-{i:D3}",
                Title = $"Title {i:D3}",
                Url = $"https://wolnelektury.pl/book-{i}",
                Author = "Test Author",
            })
            .ToArray();

    private static (BookService service, FakeWolneLekturyClient client) CreateService(IReadOnlyList<UpstreamBook> books)
    {
        // Use the real HybridCache so caching behavior is exercised, not mocked.
        var services = new ServiceCollection();
        services.AddHybridCache();
        var cache = services.BuildServiceProvider().GetRequiredService<HybridCache>();
        var client = new FakeWolneLekturyClient(books);
        var mapper = new BookMapper(Options);
        var service = new BookService(client, cache, mapper,MSOptions.Create(Options));
        return (service, client);
    }

    private static BookQuery Query(int page, int size) => new()
    {
        Page = PageRequest.Create(page, size),
        SortBy = BookSortField.Title,
    };

    [Fact]
    public async Task GetBooks_enriches_only_the_current_page_not_the_whole_list()
    {
        var (service, client) = CreateService(SampleBooks(100));

        var result = await service.GetBooksAsync(Query(page: 1, size: 10));

        result.Items.Count.ShouldBe(10);
        result.TotalItems.ShouldBe(100);
        result.Items.ShouldAllBe(b => b.Description != null); // enriched
        client.BookListCalls.ShouldBe(1);
        client.DetailCalls.ShouldBe(10); // exactly one per item on the page — not 100
    }

    [Fact]
    public async Task Repeated_calls_are_served_from_cache_without_hitting_upstream_again()
    {
        var (service, client) = CreateService(SampleBooks(30));

        await service.GetBooksAsync(Query(1, 10));
        await service.GetBooksAsync(Query(1, 10)); // same page again

        client.BookListCalls.ShouldBe(1); // list cached
        client.DetailCalls.ShouldBe(10);  // details cached; no second round
    }

    [Fact]
    public async Task Second_page_reuses_the_cached_list_and_enriches_fresh_items()
    {
        var (service, client) = CreateService(SampleBooks(30));

        await service.GetBooksAsync(Query(1, 10));
        await service.GetBooksAsync(Query(2, 10));

        client.BookListCalls.ShouldBe(1);  // list fetched once, reused for page 2
        client.DetailCalls.ShouldBe(20);   // 10 for page 1 + 10 new for page 2
    }

    [Fact]
    public async Task GetBookById_returns_null_for_unknown_slug()
    {
        var (service, _) = CreateService(SampleBooks(5));

        (await service.GetBookByIdAsync("does-not-exist")).ShouldBeNull();
    }

    [Fact]
    public async Task GetBookById_maps_detail_including_description()
    {
        var (service, _) = CreateService(SampleBooks(5));

        var book = await service.GetBookByIdAsync("book-002");

        book.ShouldNotBeNull();
        book!.Id.ShouldBe("book-002");
        book.Description.ShouldBe("Excerpt of Title 002");
    }
}
