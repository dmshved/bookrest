using BookRest.Api.IntegrationTests.Common.Models;

namespace BookRest.Api.IntegrationTests.Infrastructure;

internal static class AccountTestExtensions
{
    /// <summary>
    /// Logins the authenticated user.
    /// </summary>
    /// <param name="factory">The test web application factory.</param>
    /// <param name="email">Users email.</param>
    /// <param name="password">Users password.</param>
    /// <returns>An <see cref="AuthenticatedUser"/> containing authenticated customer data.</returns>
    public static async Task<AuthenticatedUser> LoginAuthenticatedUserAsync(
        this BookRestWebApplicationFactory factory,
        string email,
        string password = AuthenticationHttpClientExtensions.DefaultPassword)
    {
        var authResponse = await factory.CreateClient().LoginAsync(email, password);

        var authHttpClient = factory.CreateClientWithBearerToken(authResponse.AccessToken);

        return new AuthenticatedUser(
            Client: authHttpClient,
            AuthResponse: authResponse,
            Email: email);
    }

    /// <summary>
    /// Registers and authenticates the customer.
    /// </summary>
    /// <param name="factory">The test web application factory.</param>
    /// <returns>An <see cref="AuthenticatedUser"/> containing authenticated customer data.</returns>
    public static async Task<AuthenticatedUser> RegisterAuthenticatedCustomerAsync(this BookRestWebApplicationFactory factory)
    {
        var email = await factory.CreateClient().RegisterCustomerAsync();

        return await factory.LoginAuthenticatedUserAsync(email);
    }

    /// <summary>
    /// Registers and authenticates the owner.
    /// </summary>
    /// <param name="factory">The test web application factory.</param>
    /// <returns>An <see cref="AuthenticatedUser"/> containing authenticated owner data.</returns>
    public static async Task<AuthenticatedUser> RegisterAuthenticatedOwnerAsync(this BookRestWebApplicationFactory factory)
    {
        var email = await factory.CreateClient().RegisterOwnerAsync();

        return await factory.LoginAuthenticatedUserAsync(email);
    }

    /// <summary>
    /// Returns the reauthenticated http client.
    /// </summary>
    /// <param name="factory">The test web application factory.</param>
    /// <param name="user">Authenticated user.</param>
    /// <param name="password">User's password.</param>
    /// <returns>The <see cref="HttpClient"/> that carries the short-lived scoped token of the given user.</returns>
    public static async Task<HttpClient> CreateReauthenticatedClientAsync(
        this BookRestWebApplicationFactory factory,
        AuthenticatedUser user,
        string password = AuthenticationHttpClientExtensions.DefaultPassword)
    {
        var reauthenticationResponse = await user.Client.ReauthenticateAsync(password);

        return factory.CreateClientWithBearerToken(reauthenticationResponse.AccessToken);
    }
}
