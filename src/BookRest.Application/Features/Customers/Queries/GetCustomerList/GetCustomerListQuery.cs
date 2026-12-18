using BookRest.Application.Common.Pagination;
using BookRest.Application.Features.Customers.Common;

namespace BookRest.Application.Features.Customers.Queries.GetCustomerList;

public sealed record GetCustomerListQuery(
    string? Search,
    int? PageSize,
    string? SortBy,
    string? SortDirection,
    string? Cursor) : IQuery<CursorPage<CustomerListItemResponseDto>>;
