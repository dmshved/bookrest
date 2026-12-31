namespace BookRest.Application.Features.Authentication.Common;

public sealed record ReauthenticationResponseDto(
    string AccessToken,
    string AccessTokenExpiresAt);
