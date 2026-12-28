using BookRest.Application.Common.Pagination;
using BookRest.Application.Features.Owners.Common;
using BookRest.Domain.Shared;

namespace BookRest.Application.Common.Interfaces.Readers;

public interface IOwnerListReader
{
    Task<Result<CursorPage<OwnerListItemResponseDto>>> ReadAsync(
        string? search = null,
        int? pageSize = null,
        string? sortDirection = null,
        string? cursor = null,
        CancellationToken cancellationToken = default);
}
