namespace BookRest.Domain.Errors;

/// <summary>
/// Represents domain customer errors.
/// </summary>
public static class CustomerErrors
{
    public static Error AlreadyExists(string email) =>
        new("Customer.AlreadyExists",
            $"Customer with specified email '{email}' already exists.",
            ErrorType.Conflict);

    public static Error NotFoundById(Guid applicationUserId) =>
        new("Customer.NotFoundById",
            $"Customer with specified id '{applicationUserId}' was not found.",
            ErrorType.NotFound);

    public static Error NotFoundByEmail(string email) =>
        new("Customer.NotFoundByEmail",
            $"Customer with specified email '{email}' was not found.",
            ErrorType.NotFound);

    public static Error MissingEmail(Guid applicationUserId) =>
        new("Customer.MissingEmail",
            $"Customer with specified id '{applicationUserId}' has no email address.",
            ErrorType.Failure);
}
