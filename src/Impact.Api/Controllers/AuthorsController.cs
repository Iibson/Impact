using Impact.Api.Querying;
using Impact.Core.Abstractions;
using Impact.Core.Contracts;
using Impact.Core.Pagination;
using Impact.Core.Querying;
using Microsoft.AspNetCore.Mvc;

namespace Impact.Api.Controllers;

[ApiController]
[Route("api/v1/authors")]
[Produces("application/json")]
public sealed class AuthorsController : ControllerBase
{
    private readonly IAuthorService _authors;
    private readonly IBookService _books;

    public AuthorsController(IAuthorService authors, IBookService books)
    {
        _authors = authors;
        _books = books;
    }

    /// <summary>Lists authors with ordering and pagination.</summary>
    /// <param name="sort">Order by: <c>name</c> (default).</param>
    /// <param name="order"><c>asc</c> (default) or <c>desc</c>.</param>
    /// <param name="page">1-based page number (default 1).</param>
    /// <param name="pageSize">Items per page (default 20, max 100).</param>
    [HttpGet(Name = "GetAuthors")]
    [ProducesResponseType(typeof(PagedResult<AuthorDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResult<AuthorDto>>> GetAuthors(
        [FromQuery] string? sort,
        [FromQuery] string? order,
        [FromQuery] int? page,
        [FromQuery] int? pageSize,
        CancellationToken ct)
    {
        if (!ListQueryParsing.TryParseAuthorSort(sort, out var sortField, out var sortError))
        {
            return ValidationProblem(sortError!);
        }

        if (!ListQueryParsing.TryParseDirection(order, out var direction, out var orderError))
        {
            return ValidationProblem(orderError!);
        }

        var query = new AuthorQuery
        {
            SortBy = sortField,
            Direction = direction,
            Page = PageRequest.Create(page, pageSize),
        };

        var result = await _authors.GetAuthorsAsync(query, ct);
        return Ok(result);
    }

    /// <summary>Lists the books written by a given author (by author slug).</summary>
    /// <param name="authorId">Author slug, e.g. <c>boleslaw-prus</c>.</param>
    [HttpGet("{authorId}/books", Name = "GetBooksByAuthor")]
    [ProducesResponseType(typeof(PagedResult<BookDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResult<BookDto>>> GetBooksByAuthor(
        [FromRoute] string authorId,
        [FromQuery] string? kind,
        [FromQuery] string? genre,
        [FromQuery] string? epoch,
        [FromQuery] string? sort,
        [FromQuery] string? order,
        [FromQuery] int? page,
        [FromQuery] int? pageSize,
        CancellationToken ct)
    {
        if (!ListQueryParsing.TryParseBookSort(sort, out var sortField, out var sortError))
        {
            return ValidationProblem(sortError!);
        }

        if (!ListQueryParsing.TryParseDirection(order, out var direction, out var orderError))
        {
            return ValidationProblem(orderError!);
        }

        var query = new BookQuery
        {
            Kind = kind,
            Genre = genre,
            Epoch = epoch,
            SortBy = sortField,
            Direction = direction,
            Page = PageRequest.Create(page, pageSize),
        };

        var result = await _books.GetBooksByAuthorAsync(authorId, query, ct);
        return Ok(result);
    }
}
