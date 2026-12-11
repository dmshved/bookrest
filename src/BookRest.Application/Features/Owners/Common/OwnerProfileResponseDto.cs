namespace BookRest.Application.Features.Owners.Common;

/// <summary>
/// Represents a public owner profile.
/// </summary>
/// <param name="UserId">The public id of an owner is the account id.</param>
/// <param name="UserName">The name of the owner.</param>
/// <param name="Email">The email address of an owner.</param>
public sealed record OwnerProfileResponseDto(
    Guid UserId,
    string UserName,
    string Email);
