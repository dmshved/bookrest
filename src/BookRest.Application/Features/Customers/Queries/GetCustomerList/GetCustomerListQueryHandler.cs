using BookRest.Application.Common.Errors;
using BookRest.Application.Common.Interfaces;
using BookRest.Application.Common.Pagination;
using BookRest.Application.Features.Customers.Common;
using BookRest.Domain.Shared;

namespace BookRest.Application.Features.Customers.Queries.GetCustomerList;

public class GetCustomerListQueryHandler : IQueryHandler<GetCustomerListQuery, CursorPage<CustomerListItemResponseDto>>
{
    private readonly IApplicationDbContext _context;

    public GetCustomerListQueryHandler(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Result<CursorPage<CustomerListItemResponseDto>>> Handle(GetCustomerListQuery request, CancellationToken cancellationToken)
    {
        // Clamp page size
        var pageSize = Math.Clamp(
            value: request.PageSize ?? PaginationLimits.DefaultPageSize,
            min: 1,
            max: PaginationLimits.MaxPageSize);

        // Determine the sorting order
        var descending = !string.Equals(request.SortDirection, "asc", StringComparison.OrdinalIgnoreCase);

        // In case cursor was provided - decode it
        CreatedAtCursor? after = null;
        if (!string.IsNullOrWhiteSpace(request.Cursor))
        {
            after = CreatedAtCursor.Decode(request.Cursor);
            if (after == null)
            {
                return Result<CursorPage<CustomerListItemResponseDto>>.Failure(PaginationErrors.InvalidCursor());
            }
        }

        var query = _context.Customers.AsNoTracking();

        var search = request.Search?.Trim()
            .ToLowerInvariant();

        if (!string.IsNullOrEmpty(search))
        {
            query = query.Where(c => c.UserName.ToLower().Contains(search));
        }

        // If a cursor is provided, retrieve records that come after the last record of the previous page
        if (after != null)
        {
            var afterCreatedAt = Instant.FromDateTimeOffset(after.CreatedAt);

            query = descending
                ? query.Where(c => c.CreatedAt < afterCreatedAt || (c.CreatedAt == afterCreatedAt && c.ApplicationUserId.CompareTo(after.LastId) < 0))
                : query.Where(c => c.CreatedAt > afterCreatedAt || (c.CreatedAt == afterCreatedAt && c.ApplicationUserId.CompareTo(after.LastId) > 0));
        }

        // Order records
        query = descending
            ? query.OrderByDescending(c => c.CreatedAt).ThenByDescending(c => c.ApplicationUserId)
            : query.OrderBy(c => c.CreatedAt).ThenBy(c => c.ApplicationUserId);

        // One additional row tells whether another page exists
        var rows = await query.Take(pageSize + 1)
            .Select(c => new { c.ApplicationUserId, c.UserName, c.Email, c.CreatedAt })
            .ToListAsync(cancellationToken);

        // Map rows to the customer list item dto
        var data = rows.Select(r => new CustomerListItemResponseDto(
                r.ApplicationUserId,
                r.UserName,
                r.Email.Value.ToLowerInvariant(),
                r.CreatedAt.ToDateTimeOffset()))
            .ToList();

        // Build cursor page
        var page = CursorPageBuilder.Build(
            fetched: data,
            pageSize: pageSize,
            encodeCursor: last => CreatedAtCursor.Encode(new CreatedAtCursor(last.CreatedAt, last.UserId)));

        return Result<CursorPage<CustomerListItemResponseDto>>.Success(page);
    }
}
