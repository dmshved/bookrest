using BookRest.Application.Common.Errors;
using BookRest.Application.Common.Interfaces;
using BookRest.Application.Common.Interfaces.Readers;
using BookRest.Application.Common.Pagination;
using BookRest.Application.Features.Owners.Common;
using BookRest.Domain.Entities;
using BookRest.Domain.Shared;
using BookRest.Infrastructure.Data.Helpers;
using Microsoft.EntityFrameworkCore;

namespace BookRest.Infrastructure.Data.Readers;

public class OwnerListReader : IOwnerListReader
{
    private readonly IApplicationDbContext _context;

    public OwnerListReader(IApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Result<CursorPage<OwnerListItemResponseDto>>> ReadAsync(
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
                return Result<CursorPage<OwnerListItemResponseDto>>.Failure(PaginationErrors.InvalidCursor());
            }
        }

        IQueryable<Owner> query;

        if (string.IsNullOrEmpty(search))
        {
            query = _context.Owners;
        }
        else
        {
            var searchTerm = search.Trim();
            var pattern = $"%{PostgresLikeEscaper.Escape(searchTerm)}%";

            // Search by username and email
            query = _context.Owners.FromSql(
                $"""
                 SELECT * FROM "Owners"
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

        // Map rows to the owner list item dto
        var data = rows.Select(r => new OwnerListItemResponseDto(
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

        return Result<CursorPage<OwnerListItemResponseDto>>.Success(page);
    }
}
