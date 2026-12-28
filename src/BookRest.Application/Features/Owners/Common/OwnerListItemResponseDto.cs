namespace BookRest.Application.Features.Owners.Common;

public sealed record OwnerListItemResponseDto(
    Guid UserId,
    string UserName,
    string Email,
    DateTimeOffset CreatedAt);
