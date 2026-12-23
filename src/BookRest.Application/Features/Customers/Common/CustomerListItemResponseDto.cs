namespace BookRest.Application.Features.Customers.Common;

public sealed record CustomerListItemResponseDto(
    Guid UserId,
    string UserName,
    string Email,
    DateTimeOffset CreatedAt);
