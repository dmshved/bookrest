using BookRest.Application.Common.Interfaces.Readers;
using BookRest.Application.Common.Pagination;
using BookRest.Application.Features.Customers.Common;
using BookRest.Domain.Shared;

namespace BookRest.Application.Features.Customers.Queries.GetCustomerList;

public class GetCustomerListQueryHandler : IQueryHandler<GetCustomerListQuery, CursorPage<CustomerListItemResponseDto>>
{
    private readonly ICustomerListReader _listReader;

    public GetCustomerListQueryHandler(ICustomerListReader listReader)
    {
        _listReader = listReader;
    }

    public Task<Result<CursorPage<CustomerListItemResponseDto>>> Handle(GetCustomerListQuery request, CancellationToken cancellationToken)
    {
        return _listReader.ReadAsync(request.Search, request.PageSize, request.SortDirection, request.Cursor, cancellationToken);
    }
}
