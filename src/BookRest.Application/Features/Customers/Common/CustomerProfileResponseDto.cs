namespace BookRest.Application.Features.Customers.Common;

/// <summary>
/// Represents a public customer profile.
/// </summary>
/// <param name="UserId">The public id of a customer is the account id.</param>
/// <param name="UserName">The name of the customer.</param>
/// <param name="Email">The email address of a customer.</param>
public sealed record CustomerProfileResponseDto(
    Guid UserId,
    string UserName,
    string Email);
