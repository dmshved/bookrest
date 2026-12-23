namespace BookRest.Application.Common.Pagination;

/// <summary>
/// Represents a page of results retrieved using cursor-based pagination.
/// </summary>
/// <param name="Data">Data retrieved for the current page.</param>
/// <param name="NextCursor">The cursor to use when retrieving the next page (null if there is no next page).</param>
/// <param name="HasMore">Indicates whether additional items are available.</param>
/// <typeparam name="T">The type of items in the data.</typeparam>
public sealed record CursorPage<T>(IReadOnlyList<T> Data, string? NextCursor, bool HasMore);
