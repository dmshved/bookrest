using BookRest.Api.IntegrationTests.Common.Models;

namespace BookRest.Api.IntegrationTests.Infrastructure;

internal static class AccountTestExtensions
{
    /// <summary>
    /// Registers and authenticates the customer.
    /// </summary>
    /// <param name="factory">The test web application factory.</param>
    /// <returns>An <see cref="AuthenticatedUser"/> containing authenticated customer data.</returns>
    public static async Task<AuthenticatedUser> RegisterAuthenticatedCustomerAsync(this BookRestWebApplicationFactory factory)
    {
        var httpClient = factory.CreateClient();
        var email = await httpClient.RegisterCustomerAsync();
        var authResponse = await httpClient.LoginAsync(email);

        using var authenticatedHttpClient = factory.CreateClientWithBearerToken(authResponse.AccessToken);

        return new AuthenticatedUser(
            Client: authenticatedHttpClient,
            AuthResponse: authResponse,
            Email: email);
    }

    /// <summary>
    /// Registers and authenticates the owner.
    /// </summary>
    /// <param name="factory">The test web application factory.</param>
    /// <returns>An <see cref="AuthenticatedUser"/> containing authenticated owner data.</returns>
    public static async Task<AuthenticatedUser> RegisterAuthenticatedOwnerAsync(this BookRestWebApplicationFactory factory)
    {
        var httpClient = factory.CreateClient();
        var email = await httpClient.RegisterOwnerAsync();
        var authResponse = await httpClient.LoginAsync(email);

        using var authenticatedHttpClient = factory.CreateClientWithBearerToken(authResponse.AccessToken);

        return new AuthenticatedUser(
            Client: authenticatedHttpClient,
            AuthResponse: authResponse,
            Email: email);
    }
}
