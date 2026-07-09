using Impact.Core.Contracts;
using Impact.Core.Pagination;
using Impact.Core.Querying;

namespace Impact.Core.Abstractions;

public interface IAuthorService
{
    Task<PagedResult<AuthorDto>> GetAuthorsAsync(AuthorQuery query, CancellationToken ct = default);
}
