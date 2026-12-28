using BookRest.Application.Common.Interfaces.Readers;
using BookRest.Application.Common.Pagination;
using BookRest.Application.Features.Owners.Common;
using BookRest.Domain.Shared;

namespace BookRest.Application.Features.Owners.Queries.GetOwnerList;

public class GetOwnerListQueryHandler : IQueryHandler<GetOwnerListQuery, CursorPage<OwnerListItemResponseDto>>
{
    private readonly IOwnerListReader _listReader;

    public GetOwnerListQueryHandler(IOwnerListReader listReader)
    {
        _listReader = listReader;
    }

    public Task<Result<CursorPage<OwnerListItemResponseDto>>> Handle(GetOwnerListQuery request, CancellationToken cancellationToken)
    {
        return _listReader.ReadAsync(request.Search, request.PageSize, request.SortDirection, request.Cursor, cancellationToken);
    }
}
