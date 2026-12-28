using BookRest.Application.Common.Pagination;
using BookRest.Application.Features.Owners.Common;

namespace BookRest.Application.Features.Owners.Queries.GetOwnerList;

public sealed record GetOwnerListQuery(
    string? Search,
    int? PageSize,
    string? SortBy,
    string? SortDirection,
    string? Cursor) : IQuery<CursorPage<OwnerListItemResponseDto>>;

