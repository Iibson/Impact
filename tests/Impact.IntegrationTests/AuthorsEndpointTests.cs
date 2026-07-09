using Impact.Core.Contracts;
using Impact.Core.Pagination;
using Impact.IntegrationTests.Infrastructure;
using Shouldly;

namespace Impact.IntegrationTests;

public class AuthorsEndpointTests : IClassFixture<ImpactApiFactory>
{
    private readonly HttpClient _client;

    public AuthorsEndpointTests(ImpactApiFactory factory) => _client = factory.CreateClient();

    [Fact]
    public async Task GetAuthors_returns_authors_ordered_by_name_ascending_by_default()
    {
        var page = await _client.GetJsonAsync<PagedResult<AuthorDto>>("/api/v1/authors");

        page!.TotalItems.ShouldBe(3);
        page.Items.Select(a => a.Name).ShouldBe(["Adam Mickiewicz", "Bolesław Prus", "Zofia Nałkowska"]);
        page.Items[0].Id.ShouldBe("adam-mickiewicz");
    }

    [Fact]
    public async Task GetAuthors_orders_by_name_descending()
    {
        var page = await _client.GetJsonAsync<PagedResult<AuthorDto>>("/api/v1/authors?order=desc");

        page!.Items.First().Name.ShouldBe("Zofia Nałkowska");
    }

    [Fact]
    public async Task GetAuthors_paginates()
    {
        var page = await _client.GetJsonAsync<PagedResult<AuthorDto>>("/api/v1/authors?page=1&pageSize=2");

        page!.Items.Count.ShouldBe(2);
        page.TotalItems.ShouldBe(3);
        page.HasNext.ShouldBeTrue();
    }

    [Fact]
    public async Task GetBooksByAuthor_returns_that_authors_books()
    {
        var page = await _client.GetJsonAsync<PagedResult<BookDto>>("/api/v1/authors/test-author/books");

        page!.TotalItems.ShouldBe(2); // upstream author-filtered stub
        page.Items.ShouldAllBe(b => b.Description != null);
    }
}
