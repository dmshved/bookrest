namespace BookRest.Domain.Errors;

/// <summary>
/// Represents domain owner errors.
/// </summary>
public static class OwnerErrors
{
    public static Error AlreadyExists(string email) =>
        new("Owner.AlreadyExists",
            $"Owner with specified email '{email}' already exists.",
            ErrorType.Conflict);

    public static Error NotFoundById(Guid applicationUserId) =>
        new("Owner.NotFoundById",
            $"Owner with specified id '{applicationUserId}' was not found.",
            ErrorType.NotFound);

    public static Error NotFoundByEmail(string email) =>
        new("Owner.NotFoundByEmail",
            $"Owner with specified email '{email}' was not found.",
            ErrorType.NotFound);

    public static Error MissingEmail(Guid applicationUserId) =>
        new("Owner.MissingEmail",
            $"Owner with specified id '{applicationUserId}' has no email address.",
            ErrorType.Failure);
}
