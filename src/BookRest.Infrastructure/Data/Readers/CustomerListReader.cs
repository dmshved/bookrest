using BookRest.Application.Common.Errors;
using BookRest.Application.Common.Interfaces;
using BookRest.Application.Common.Interfaces.Readers;
using BookRest.Application.Common.Pagination;
using BookRest.Application.Features.Customers.Common;
using BookRest.Domain.Entities;
using BookRest.Domain.Shared;
using Microsoft.EntityFrameworkCore;

namespace BookRest.Infrastructure.Data.Readers;

public class CustomerListReader : ICustomerListReader
{
    private readonly IApplicationDbContext _context;

    public CustomerListReader(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Result<CursorPage<CustomerListItemResponseDto>>> ReadAsync(
        string? search = null,
        int? pageSize = null,
        string? sortDirection = null,
        string? cursor = null,
        CancellationToken cancellationToken = default)
    {
        // Clamp page size
        var size = Math.Clamp(
            value: pageSize ?? PaginationLimits.DefaultPageSize,
            min: 1,
            max: PaginationLimits.MaxPageSize);

        // Determine the sorting order
        var descending = !string.Equals(sortDirection, "asc", StringComparison.OrdinalIgnoreCase);

        // In case cursor was provided - decode it
        CreatedAtCursor? after = null;
        if (!string.IsNullOrWhiteSpace(cursor))
        {
            after = CreatedAtCursor.Decode(cursor);
            if (after == null)
            {
                return Result<CursorPage<CustomerListItemResponseDto>>.Failure(PaginationErrors.InvalidCursor());
            }
        }

        IQueryable<Customer> query;

        if (string.IsNullOrEmpty(search))
        {
            query = _context.Customers;
        }
        else
        {
            var searchTerm = search.Trim();
            var pattern = $"%{Escape(searchTerm)}%";

            // Search by username and email
            query = _context.Customers.FromSql(
                $"""
                 SELECT * FROM "Customers"
                 WHERE "UserName" ILIKE {pattern} OR "Email" ILIKE {pattern}
                 """);
        }

        query = query.AsNoTracking();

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
        var rows = await query.Take(size + 1)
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
            pageSize: size,
            encodeCursor: last => CreatedAtCursor.Encode(new CreatedAtCursor(last.CreatedAt, last.UserId)));

        return Result<CursorPage<CustomerListItemResponseDto>>.Success(page);
    }

    /// <summary>
    /// Escapes special characters for ILIKE in PostgreSQL.
    /// </summary>
    /// <param name="term">The term to escape.</param>
    /// <returns>The escaped version of <paramref name="term"/>.</returns>
    private static string Escape(string term)
    {
        return term.Replace(@"\", @"\\")
            .Replace(@"%", @"\%")
            .Replace(@"_", @"\_");
    }
}
