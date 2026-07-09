using Impact.Api.Querying;
using Impact.Core.Abstractions;
using Impact.Core.Contracts;
using Impact.Core.Pagination;
using Impact.Core.Querying;
using Microsoft.AspNetCore.Mvc;

namespace Impact.Api.Controllers;

[ApiController]
[Route("api/v1/books")]
[Produces("application/json")]
public sealed class BooksController : ControllerBase
{
    private readonly IBookService _books;

    public BooksController(IBookService books) => _books = books;

    /// <summary>Lists books with optional filtering, ordering and pagination.</summary>
    /// <param name="kind">Filter by literary kind slug, e.g. <c>epika</c>, <c>liryka</c>.</param>
    /// <param name="genre">Filter by genre slug, e.g. <c>powiesc</c>.</param>
    /// <param name="epoch">Filter by epoch slug, e.g. <c>pozytywizm</c>.</param>
    /// <param name="sort">Order by: <c>title</c> (default), <c>author</c>, or <c>epoch</c>.</param>
    /// <param name="order"><c>asc</c> (default) or <c>desc</c>.</param>
    /// <param name="page">1-based page number (default 1).</param>
    /// <param name="pageSize">Items per page (default 20, max 100).</param>
    [HttpGet(Name = "GetBooks")]
    [ProducesResponseType(typeof(PagedResult<BookDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResult<BookDto>>> GetBooks(
        [FromQuery] string? kind,
        [FromQuery] string? genre,
        [FromQuery] string? epoch,
        [FromQuery] string? sort,
        [FromQuery] string? order,
        [FromQuery] int? page,
        [FromQuery] int? pageSize,
        CancellationToken ct)
    {
        if (!TryBuildQuery(sort, order, kind, genre, epoch, page, pageSize, out var query, out var problem))
        {
            return problem!;
        }

        var result = await _books.GetBooksAsync(query!, ct);
        return Ok(result);
    }

    /// <summary>Returns a single book by its id (slug).</summary>
    [HttpGet("{id}", Name = "GetBookById")]
    [ProducesResponseType(typeof(BookDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BookDto>> GetBookById([FromRoute] string id, CancellationToken ct)
    {
        var book = await _books.GetBookByIdAsync(id, ct);
        return book is null
            ? Problem(statusCode: StatusCodes.Status404NotFound, title: "Book not found", detail: $"No book exists with id '{id}'.")
            : Ok(book);
    }

    private bool TryBuildQuery(
        string? sort,
        string? order,
        string? kind,
        string? genre,
        string? epoch,
        int? page,
        int? pageSize,
        out BookQuery? query,
        out ActionResult? problem)
    {
        query = null;
        problem = null;

        if (!ListQueryParsing.TryParseBookSort(sort, out var sortField, out var sortError))
        {
            problem = ValidationProblem(sortError!);
            return false;
        }

        if (!ListQueryParsing.TryParseDirection(order, out var direction, out var orderError))
        {
            problem = ValidationProblem(orderError!);
            return false;
        }

        query = new BookQuery
        {
            Kind = kind,
            Genre = genre,
            Epoch = epoch,
            SortBy = sortField,
            Direction = direction,
            Page = PageRequest.Create(page, pageSize),
        };
        return true;
    }
}
