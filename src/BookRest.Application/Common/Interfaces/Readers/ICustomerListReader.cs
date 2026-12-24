using BookRest.Application.Common.Pagination;
using BookRest.Application.Features.Customers.Common;
using BookRest.Domain.Shared;

namespace BookRest.Application.Common.Interfaces.Readers;

public interface ICustomerListReader
{
    Task<Result<CursorPage<CustomerListItemResponseDto>>> ReadAsync(
        string? search = null,
        int? pageSize = null,
        string? sortDirection = null,
        string? cursor = null,
        CancellationToken cancellationToken = default);
}
