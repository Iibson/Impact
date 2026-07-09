using System.Net;
using System.Net.Http.Json;
using Impact.Core.Contracts;
using Impact.Core.Pagination;
using Impact.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Shouldly;

namespace Impact.IntegrationTests;

public class BooksEndpointTests : IClassFixture<ImpactApiFactory>
{
    private readonly HttpClient _client;

    public BooksEndpointTests(ImpactApiFactory factory) => _client = factory.CreateClient();

    [Fact]
    public async Task GetBooks_returns_a_paged_envelope_with_metadata()
    {
        var page = await _client.GetJsonAsync<PagedResult<BookDto>>("/api/v1/books?page=1&pageSize=10");

        page.ShouldNotBeNull();
        page!.Items.Count.ShouldBe(10);
        page.Page.ShouldBe(1);
        page.PageSize.ShouldBe(10);
        page.TotalItems.ShouldBe(50);
        page.TotalPages.ShouldBe(5);
        page.HasNext.ShouldBeTrue();
        page.HasPrevious.ShouldBeFalse();
    }

    [Fact]
    public async Task GetBooks_populates_the_required_response_fields_including_description()
    {
        var page = await _client.GetJsonAsync<PagedResult<BookDto>>("/api/v1/books?pageSize=5");

        var book = page!.Items[0];
        book.Id.ShouldNotBeNullOrWhiteSpace();
        book.Title.ShouldNotBeNullOrWhiteSpace();
        book.Url.ShouldStartWith("https://");
        book.Thumbnail.ShouldNotBeNullOrWhiteSpace();
        book.Description.ShouldNotBeNullOrWhiteSpace(); // enriched from detail
        book.Authors.ShouldNotBeEmpty();
        book.Authors[0].Id.ShouldNotBeNullOrWhiteSpace();
        book.Authors[0].Name.ShouldNotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task GetBooks_orders_by_title_descending()
    {
        var page = await _client.GetJsonAsync<PagedResult<BookDto>>("/api/v1/books?sort=title&order=desc&pageSize=3");

        var titles = page!.Items.Select(b => b.Title).ToArray();
        titles.ShouldBe(titles.OrderByDescending(t => t).ToArray());
        titles[0].ShouldBe("Title 050");
    }

    [Fact]
    public async Task GetBooks_pagination_advances_to_the_next_slice()
    {
        var p1 = await _client.GetJsonAsync<PagedResult<BookDto>>("/api/v1/books?page=1&pageSize=10&sort=title");
        var p2 = await _client.GetJsonAsync<PagedResult<BookDto>>("/api/v1/books?page=2&pageSize=10&sort=title");

        p1!.Items.Select(b => b.Id).ShouldNotContain(p2!.Items.First().Id);
        p2.Items[0].Title.ShouldBe("Title 011");
    }

    [Fact]
    public async Task GetBooks_filters_by_epoch_via_upstream()
    {
        var page = await _client.GetJsonAsync<PagedResult<BookDto>>("/api/v1/books?epoch=pozytywizm");

        page!.TotalItems.ShouldBe(3); // upstream filtered stub
    }

    [Fact]
    public async Task GetBookById_returns_a_single_book()
    {
        var book = await _client.GetJsonAsync<BookDto>("/api/v1/books/book-002");

        book.ShouldNotBeNull();
        book!.Id.ShouldBe("book-002");
        book.Description.ShouldBe("Excerpt of Title 002");
        book.Authors[0].Id.ShouldBe("test-author");
    }

    [Fact]
    public async Task GetBookById_returns_404_problem_for_unknown_slug()
    {
        var response = await _client.GetAsync("/api/v1/books/nope");

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);

        // Body is an RFC 7807 ProblemDetails carrying the status and our correlation id.
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        problem.ShouldNotBeNull();
        problem!.Status.ShouldBe(404);
        problem.Title.ShouldNotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task GetBooks_rejects_an_invalid_sort_with_400()
    {
        var response = await _client.GetAsync("/api/v1/books?sort=banana");

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Every_response_carries_a_correlation_id_header()
    {
        var response = await _client.GetAsync("/api/v1/books?pageSize=1");

        response.Headers.Contains("X-Correlation-ID").ShouldBeTrue();
    }
}
