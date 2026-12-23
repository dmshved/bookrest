using BookRest.Domain.Shared;

namespace BookRest.Application.Common.Errors;

/// <summary>
/// Represents application pagination errors.
/// </summary>
public static class PaginationErrors
{
    public static Error InvalidCursor() =>
        new("Pagination.InvalidCursor",
            "The cursor is invalid or does not match the requested sort order.",
            ErrorType.Validation);
}
