namespace BookRest.Application.Common.Pagination;

/// <summary>
/// Represents a builder for cursor-based pagination response from a collection of fetched records.
/// </summary>
public static class CursorPageBuilder
{
    /// <summary>
    /// Creates a page of results and determines whether more records are available.
    /// </summary>
    /// <param name="fetched">Records fetched from the database. Records are expected to contain up to <paramref name="pageSize"/> + 1 records.</param>
    /// <param name="pageSize">The maximum number of records for the page.</param>
    /// <param name="encodeCursor">A function that encodes the last returned record into a continuation cursor.</param>
    /// <typeparam name="T">The type of records in the collection.</typeparam>
    /// <returns>A <see cref="CursorPage{T}"/> containing the page data, the next cursor,
    /// and an indicator of whether more records are available.</returns>
    public static CursorPage<T> Build<T>(IReadOnlyList<T> fetched, int pageSize, Func<T, string> encodeCursor)
    {
        var hasMore = fetched.Count > pageSize;

        var data = hasMore
            // If more records are received than page size, the extra record must be removed
            ? fetched.Take(pageSize).ToList()
            : fetched;

        // Check whether a cursor needs to be created for the next page
        // The next cursor points at the last item the client receives, never at the extra row
        var nextCursor = hasMore
            ? encodeCursor(data[^1])
            : null;

        return new CursorPage<T>(data, nextCursor, hasMore);
    }
}
