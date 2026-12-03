namespace BookRest.Domain.Shared.Extensions;

public static class ResultExtensions
{
    /// <summary>
    /// Converts a failed <see cref="Result"/> into a failed <see cref="Result{T}"/> of another type,
    /// keeping validation errors when the original type is an <see cref="IValidationResult"/>.
    /// </summary>
    /// <param name="result">The failed result to convert.</param>
    /// <typeparam name="T">The type of the result to return.</typeparam>
    /// <returns>A failed <see cref="Result{T}"/> carrying the same error  or errors as <paramref name="result"/>.</returns>
    /// <exception cref="InvalidOperationException">Thrown if <paramref name="result"/> is successful.</exception>
    public static Result<T> ToFailure<T>(this Result result)
    {
        if (result.IsSuccess)
        {
            throw new InvalidOperationException("Cannot convert a successful result into a failure.");
        }

        if (result is IValidationResult validationResult)
        {
            return ValidationResult<T>.WithErrors(validationResult.Errors);
        }

        return Result<T>.Failure(result.Error!.Value);
    }
}
