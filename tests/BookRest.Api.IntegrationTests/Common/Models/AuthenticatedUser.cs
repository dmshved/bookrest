using BookRest.Application.Features.Authentication.Common;

namespace BookRest.Api.IntegrationTests.Common.Models;

/// <summary>
/// Represents an authenticated user from whom requests can be sent.
/// </summary>
/// <param name="Client">Authenticated client.</param>
/// <param name="AuthResponse">Authentication data.</param>
/// <param name="Email">User email.</param>
public record AuthenticatedUser(
    HttpClient Client,
    AuthenticationResponseDto AuthResponse,
    string Email);
