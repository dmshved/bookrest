using System.Net.Http.Headers;
using BookRest.Application.Common.Interfaces;
using BookRest.Application.Common.Interfaces.Repositories;
using BookRest.Domain.Entities;
using Microsoft.Extensions.DependencyInjection;

namespace BookRest.Api.IntegrationTests.Infrastructure;

internal static class BookRestWebApplicationFactoryExtensions
{
    /// <summary>
    /// Returns refresh token stored in the database.
    /// </summary>
    /// <param name="factory">The test web application factory.</param>
    /// <param name="refreshTokenValue">The refresh token value.</param>
    /// <returns>A <see cref="RefreshToken"/> instance.</returns>
    public static async Task<RefreshToken?> GetStoredRefreshTokenAsync(this BookRestWebApplicationFactory factory, string refreshTokenValue)
    {
        using var scope = factory.Services.CreateScope();
        var refreshTokenRepository = scope.ServiceProvider.GetRequiredService<IRefreshTokenRepository>();

        return await refreshTokenRepository.GetByTokenAsync(refreshTokenValue);
    }

    /// <summary>
    /// Returns customer stored in the database.
    /// </summary>
    /// <param name="factory">The test web application factory.</param>
    /// <param name="applicationUserId">The customer application user id.</param>
    /// <returns>A <see cref="Customer"/> instance.</returns>
    public static async Task<Customer?> GetStoredCustomerByApplicationUserIdAsync(this BookRestWebApplicationFactory factory, Guid applicationUserId)
    {
        using var scope = factory.Services.CreateScope();
        var customerRepository = scope.ServiceProvider.GetRequiredService<ICustomerRepository>();

        return await customerRepository.GetByApplicationUserIdAsync(applicationUserId);
    }

    /// <summary>
    /// Returns owner stored in the database.
    /// </summary>
    /// <param name="factory">The test web application factory.</param>
    /// <param name="applicationUserId">The owner application user id.</param>
    /// <returns>A <see cref="Owner"/> instance.</returns>
    public static async Task<Owner?> GetStoredOwnerByApplicationUserIdAsync(this BookRestWebApplicationFactory factory, Guid applicationUserId)
    {
        using var scope = factory.Services.CreateScope();
        var ownerRepository = scope.ServiceProvider.GetRequiredService<IOwnerRepository>();

        return await ownerRepository.GetByApplicationUserIdAsync(applicationUserId);
    }

    /// <summary>
    /// Sets the authorization header with access token.
    /// </summary>
    /// <param name="factory">The test web application factory.</param>
    /// <param name="accessToken">The JWT access token.</param>
    /// <returns>The exact same <see cref="HttpClient"/> instance.</returns>
    public static HttpClient CreateClientWithBearerToken(this BookRestWebApplicationFactory factory, string accessToken)
    {
        var httpClient = factory.CreateClient();
        httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        return httpClient;
    }

    /// <summary>
    /// Returns the name of the stored identity user.
    /// </summary>
    /// <param name="factory">The test web application factory.</param>
    /// <param name="applicationUserId">Identity user id.</param>
    /// <returns>A <see cref="string"/> name of the identity user.</returns>
    public static async Task<string?> GetStoredApplicationUserNameAsync(this BookRestWebApplicationFactory factory, Guid applicationUserId)
    {
        using var scope = factory.Services.CreateScope();
        var identityService = scope.ServiceProvider.GetRequiredService<IIdentityService>();

        return await identityService.GetUserNameAsync(applicationUserId);
    }

    /// <summary>
    /// Returns the email of the stored identity user.
    /// </summary>
    /// <param name="factory">The test web application factory.</param>
    /// <param name="applicationUserId">Identity user id.</param>
    /// <returns>A <see cref="string"/> email of the identity user.</returns>
    public static async Task<string?> GetStoredApplicationUserEmailAsync(this BookRestWebApplicationFactory factory, Guid applicationUserId)
    {
        using var scope = factory.Services.CreateScope();
        var identityService = scope.ServiceProvider.GetRequiredService<IIdentityService>();

        return await identityService.GetUserEmailAsync(applicationUserId);
    }
}
