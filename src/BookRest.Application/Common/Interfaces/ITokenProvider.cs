using System.Security.Claims;
using BookRest.Application.Features.Authentication.Common;

namespace BookRest.Application.Common.Interfaces;

public interface ITokenProvider
{
    (string AccessToken, Instant ExpiresAt) GenerateAccessToken(ApplicationUserInfo user, IEnumerable<string> roles);
    (string AccessToken, Instant ExpiresAt) GenerateScopedAccessToken(Guid applicationUserId, string scope, int expirationMinutes = 5);
    (string RefreshToken, Instant ExpiresAt) GenerateRefreshToken();
    Task<ClaimsPrincipal?> GetPrincipalFromExpiredTokenAsync(string token);
}
