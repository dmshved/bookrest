using System.Net;
using System.Net.Http.Json;
using BookRest.Api.IntegrationTests.Common.Models;
using BookRest.Api.IntegrationTests.Infrastructure;
using BookRest.Application.Common.Interfaces;
using BookRest.Application.Common.Pagination;
using BookRest.Application.Features.Customers.Common;
using Microsoft.Extensions.DependencyInjection;

namespace BookRest.Api.IntegrationTests.Features.Account;

[Collection(IntegrationTestCollection.Name)]
public class DeleteAccountTests
{
    private readonly BookRestWebApplicationFactory _factory;

    public DeleteAccountTests(BookRestWebApplicationFactory factory)
    {
        _factory = factory;
    }

    /// <summary>
    /// Deletes the user account after re-authentication.
    /// </summary>
    /// <param name="user">Authenticated user.</param>
    /// <returns> A <see cref="HttpResponseMessage"/> containing HTTP response message including the status code and data.</returns>
    private async Task<HttpResponseMessage> DeleteAccountWithReauthenticationAsync(AuthenticatedUser user)
    {
        using var scopedClient = await _factory.CreateReauthenticatedClientAsync(user);

        return await scopedClient.DeleteAccountAsync();
    }

    [Fact]
    public async Task DeleteAccount_WhenCustomerReauthenticated_ShouldReturn204AndRemoveAccount()
    {
        var customer = await _factory.RegisterAuthenticatedCustomerAsync();
        var userId = customer.AuthResponse.UserId;

        var deleteResponse = await DeleteAccountWithReauthenticationAsync(customer);

        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);
        // Check customer was deleted
        Assert.Null(await _factory.GetStoredCustomerByApplicationUserIdAsync(userId));
        // Check identity account was deleted
        Assert.Null(await _factory.GetStoredApplicationUserEmailAsync(userId));
        // Check refresh tokens were removed
        Assert.Null(await _factory.GetStoredRefreshTokenAsync(customer.AuthResponse.RefreshToken));
    }

    [Fact]
    public async Task DeleteAccount_WhenOwnerReauthenticated_ShouldReturn204AndRemoveAccount()
    {
        var owner = await _factory.RegisterAuthenticatedOwnerAsync();
        var userId = owner.AuthResponse.UserId;

        var deleteResponse = await DeleteAccountWithReauthenticationAsync(owner);

        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);
        // Check owner was deleted
        Assert.Null(await _factory.GetStoredOwnerByApplicationUserIdAsync(userId));
        // Check identity account was deleted
        Assert.Null(await _factory.GetStoredApplicationUserEmailAsync(userId));
        // Check refresh tokens were removed
        Assert.Null(await _factory.GetStoredRefreshTokenAsync(owner.AuthResponse.RefreshToken));
    }

    [Fact]
    public async Task DeleteAccount_WhenUserHasSeveralAuthentications_ShouldRemoveAllRefreshTokens()
    {
        var customer = await _factory.RegisterAuthenticatedCustomerAsync();
        var authResponse = await _factory.CreateClient().LoginAsync(customer.Email);

        var deleteResponse = await DeleteAccountWithReauthenticationAsync(customer);

        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);
        Assert.Null(await _factory.GetStoredRefreshTokenAsync(customer.AuthResponse.RefreshToken));
        Assert.Null(await _factory.GetStoredRefreshTokenAsync(authResponse.RefreshToken));
    }

    [Fact]
    public async Task DeleteAccount_WhenUserHasNoProfile_ShouldStillDeleteIdentityUser()
    {
        var email = await _factory.CreateUserWithPermissionsAsync();
        var user = await _factory.LoginAuthenticatedUserAsync(email);

        var deleteResponse = await DeleteAccountWithReauthenticationAsync(user);

        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);
        Assert.Null(await _factory.GetStoredApplicationUserEmailAsync(user.AuthResponse.UserId));
    }

    [Fact]
    public async Task DeleteAccount_WhenAccountDeleted_ShouldRejectOldAccessAndRefreshTokensAndLogin()
    {
        var customer = await _factory.RegisterAuthenticatedCustomerAsync();

        var deleteResponse = await DeleteAccountWithReauthenticationAsync(customer);

        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);
        // The old unexpired access token is rejected
        var profileResponse = await customer.Client.GetMyCustomerProfileAsync();
        Assert.Equal(HttpStatusCode.Unauthorized, profileResponse.StatusCode);
        var reauthResponse = await customer.Client.PostReauthenticateAsync();
        Assert.Equal(HttpStatusCode.Unauthorized, reauthResponse.StatusCode);
        var refreshResponse = await _factory.CreateClient().PostRefreshAsync(customer.AuthResponse.RefreshToken);
        Assert.Equal(HttpStatusCode.Unauthorized, refreshResponse.StatusCode);
        var loginResponse = await _factory.CreateClient().PostLoginAsync(customer.Email);
        Assert.Equal(HttpStatusCode.Unauthorized, loginResponse.StatusCode);
    }

    [Fact]
    public async Task DeleteAccount_WhenScopedTokenUsedTwice_ShouldReturn401SecondTime()
    {
        var customer = await _factory.RegisterAuthenticatedCustomerAsync();
        using var scopedClient = await _factory.CreateReauthenticatedClientAsync(customer);

        var firstDelete = await scopedClient.DeleteAccountAsync();
        var secondDelete = await scopedClient.DeleteAccountAsync();

        Assert.Equal(HttpStatusCode.NoContent, firstDelete.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, secondDelete.StatusCode);
    }

    [Fact]
    public async Task DeleteAccount_WhenAccountDeleted_ShouldFreeTheEmailAndUserNameForNewRegistration()
    {
        var customer = await _factory.RegisterAuthenticatedCustomerAsync();
        var storedCustomer = (await _factory.GetStoredCustomerByApplicationUserIdAsync(customer.AuthResponse.UserId))!;
        var userName = storedCustomer.UserName;

        var deleteResponse = await DeleteAccountWithReauthenticationAsync(customer);
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);

        var registerResponse = await _factory.CreateClient().PostRegisterCustomerAsync(userName: userName, email: customer.Email);
        Assert.Equal(HttpStatusCode.OK, registerResponse.StatusCode);
    }

    [Fact]
    public async Task DeleteAccount_WhenAccountDeleted_ShouldDisappearFromAdminViews()
    {
        var viewer = await _factory.CreateCustomerViewerAsync();
        var customer = await _factory.RegisterAuthenticatedCustomerAsync();
        var userId = customer.AuthResponse.UserId;
        var storedCustomer = (await _factory.GetStoredCustomerByApplicationUserIdAsync(userId))!;
        var userName = storedCustomer.UserName;

        var deleteResponse = await DeleteAccountWithReauthenticationAsync(customer);
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);

        var profileResponse = await viewer.Client.GetCustomerProfileByIdAsync(userId);
        Assert.Equal(HttpStatusCode.NotFound, profileResponse.StatusCode);

        var listResponse = await viewer.Client.GetCustomerListAsync(search: userName);
        var customerList = await listResponse.Content.ReadFromJsonAsync<CursorPage<CustomerListItemResponseDto>>();
        Assert.Empty(customerList!.Data);
    }

    [Fact]
    public async Task DeleteAccount_WhenAccountDeleted_ShouldNotDeleteOtherAccounts()
    {
        var deleteCustomer = await _factory.RegisterAuthenticatedCustomerAsync();
        var otherCustomer = await _factory.RegisterAuthenticatedCustomerAsync();

        var deleteResponse = await DeleteAccountWithReauthenticationAsync(deleteCustomer);
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);

        var profileResponse = await otherCustomer.Client.GetMyCustomerProfileAsync();
        Assert.Equal(HttpStatusCode.OK, profileResponse.StatusCode);
        Assert.NotNull(await _factory.GetStoredCustomerByApplicationUserIdAsync(otherCustomer.AuthResponse.UserId));
        Assert.NotNull(await _factory.GetStoredRefreshTokenAsync(otherCustomer.AuthResponse.RefreshToken));
    }

    [Fact]
    public async Task DeleteAccount_WhenAccessTokenNotProvided_ShouldReturn401Unauthorized()
    {
        var deleteResponse = await _factory.CreateClient().DeleteAccountAsync();

        Assert.Equal(HttpStatusCode.Unauthorized, deleteResponse.StatusCode);
    }

    [Fact]
    public async Task DeleteAccount_WhenUsingNormalAccessToken_ShouldReturn403ForbiddenAndDeleteNothing()
    {
        var customer = await _factory.RegisterAuthenticatedCustomerAsync();

        var deleteResponse = await customer.Client.DeleteAccountAsync();

        Assert.Equal(HttpStatusCode.Forbidden, deleteResponse.StatusCode);
        Assert.NotNull(await _factory.GetStoredCustomerByApplicationUserIdAsync(customer.AuthResponse.UserId));
        var loginResponse = await _factory.CreateClient().PostLoginAsync(customer.Email);
        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);
    }

    [Fact]
    public async Task DeleteAccount_WhenScopedTokenHasAnotherScope_ShouldReturn403ForbiddenAndDeleteNothing()
    {
        var customer = await _factory.RegisterAuthenticatedCustomerAsync();
        var tokenProvider = _factory.Services.GetRequiredService<ITokenProvider>();
        var (token, _) = tokenProvider.GenerateScopedAccessToken(customer.AuthResponse.UserId, "orders:read");
        using var client = _factory.CreateClientWithBearerToken(token);

        var deleteResponse = await client.DeleteAccountAsync();

        Assert.Equal(HttpStatusCode.Forbidden, deleteResponse.StatusCode);
        Assert.NotNull(await _factory.GetStoredCustomerByApplicationUserIdAsync(customer.AuthResponse.UserId));
    }
}
