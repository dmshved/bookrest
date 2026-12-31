using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using BookRest.Api.IntegrationTests.Infrastructure;
using BookRest.Application.Features.Authentication.Common;
using BookRest.Domain.Constants;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.JsonWebTokens;

namespace BookRest.Api.IntegrationTests.Features.Authentication;

[Collection(IntegrationTestCollection.Name)]
public class ReauthenticateTests
{
    private readonly BookRestWebApplicationFactory _factory;

    public ReauthenticateTests(BookRestWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Reauthenticate_WhenCorrectPassword_ShouldReturn200WithScopedToken()
    {
        var customer = await _factory.RegisterAuthenticatedCustomerAsync();

        var reauthenticateResponse = await customer.Client.PostReauthenticateAsync();

        Assert.Equal(HttpStatusCode.OK, reauthenticateResponse.StatusCode);
        var reauth = await reauthenticateResponse.Content.ReadFromJsonAsync<ReauthenticationResponseDto>();
        Assert.False(string.IsNullOrWhiteSpace(reauth!.AccessToken));
        Assert.NotEqual(customer.AuthResponse.AccessToken, reauth.AccessToken);
        var expiresAt = DateTimeOffset.Parse(reauth.AccessTokenExpiresAt, CultureInfo.InvariantCulture);
        var now = DateTimeOffset.UtcNow;
        Assert.InRange(actual: expiresAt, low: now.AddMinutes(4), high: now.AddMinutes(6));
    }

    [Fact]
    public async Task Reauthenticate_WhenCorrectPassword_ShouldReturnScopedTokenThatCarriesOnlyAccountDeleteScope()
    {
        var customer = await _factory.RegisterAuthenticatedCustomerAsync();

        var reauthentication = await customer.Client.ReauthenticateAsync();

        var token = new JsonWebTokenHandler().ReadJsonWebToken(reauthentication.AccessToken);
        var userId = customer.AuthResponse.UserId.ToString();
        Assert.Equal(userId, token.Subject);
        Assert.Equal(userId, token.GetClaim("application_user_id").Value);
        Assert.Equal(Policies.AccountDelete, token.GetClaim("scope").Value);
        Assert.Equal(TimeSpan.FromMinutes(5), token.ValidTo - token.IssuedAt);
        // Check token contains "scope" claim only
        Assert.DoesNotContain(token.Claims, claim => claim.Type is "role" or "email" or "name" or "permission");
    }

    [Theory]
    [InlineData(Roles.Customer)]
    [InlineData(Roles.Owner)]
    [InlineData(Roles.Administrator)]
    public async Task Reauthenticate_WhenUserHasRole_ShouldReturn200(string roleName)
    {
        var email = await _factory.CreateUserWithRoleAsync(roleName);
        var authUser = await _factory.LoginAuthenticatedUserAsync(email);

        var reauthenticationResponse = await authUser.Client.PostReauthenticateAsync();

        // Should always be 200 OK since the reauthentication endpoint is role-agnostic
        Assert.Equal(HttpStatusCode.OK, reauthenticationResponse.StatusCode);
    }

    [Fact]
    public async Task Reauthenticate_WhenUserHasNoPermissions_ShouldReturn200()
    {
        var email = await _factory.CreateUserWithPermissionsAsync();
        var authUser = await _factory.LoginAuthenticatedUserAsync(email);

        var reauthenticationResponse = await authUser.Client.PostReauthenticateAsync();

        Assert.Equal(HttpStatusCode.OK, reauthenticationResponse.StatusCode);
    }

    [Fact]
    public async Task Reauthenticate_WhenCorrectPassword_ShouldNotAffectSessionForCurrentlyAuthenticatedUser()
    {
        var customer = await _factory.RegisterAuthenticatedCustomerAsync();

        await customer.Client.ReauthenticateAsync();

        var profileResponse = await customer.Client.GetMyCustomerProfileAsync();
        Assert.Equal(HttpStatusCode.OK, profileResponse.StatusCode);
        var refreshResponse = await _factory.CreateClient().PostRefreshAsync(customer.AuthResponse.RefreshToken);
        Assert.Equal(HttpStatusCode.OK, refreshResponse.StatusCode);
    }

    [Fact]
    public async Task Reauthenticate_WhenIncorrectPassword_ShouldReturn400BadRequestAndReturnNoToken()
    {
        var customer = await _factory.RegisterAuthenticatedCustomerAsync();

        var reauthenticationResponse = await customer.Client.PostReauthenticateAsync("InvalidPassword1!");

        Assert.Equal(HttpStatusCode.BadRequest, reauthenticationResponse.StatusCode);
        var responseContent = await reauthenticationResponse.Content.ReadAsStringAsync();

        Assert.DoesNotContain("accessToken", responseContent, StringComparison.OrdinalIgnoreCase);
        var problemDetails = await reauthenticationResponse.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.Contains("Identity.InvalidCurrentPassword", problemDetails!.Errors.Keys);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Reauthenticate_WhenEmptyPassword_ShouldReturn400BadRequest(string password)
    {
        var customer = await _factory.RegisterAuthenticatedCustomerAsync();

        var reauthenticationResponse = await customer.Client.PostReauthenticateAsync(password);

        Assert.Equal(HttpStatusCode.BadRequest, reauthenticationResponse.StatusCode);
    }

    [Fact]
    public async Task Reauthenticate_WhenMissedPassword_ShouldReturn400BadRequest()
    {
        var customer = await _factory.RegisterAuthenticatedCustomerAsync();

        var reauthenticationResponse = await customer.Client.PostAsJsonAsync("/api/v1/auth/reauthenticate", new { });

        Assert.Equal(HttpStatusCode.BadRequest, reauthenticationResponse.StatusCode);
    }

    [Fact]
    public async Task Reauthenticate_WhenAccessTokenNotProvided_ShouldReturn401Unauthorized()
    {
        var reauthenticationResponse = await _factory.CreateClient().PostReauthenticateAsync();

        Assert.Equal(HttpStatusCode.Unauthorized, reauthenticationResponse.StatusCode);
    }

    [Fact]
    public async Task Reauthenticate_WhenScopedTokenUsedOnPermissionProtectedEndpoint_ShouldReturn403Forbidden()
    {
        var customer = await _factory.RegisterAuthenticatedCustomerAsync();
        using var scopedClient = await _factory.CreateReauthenticatedClientAsync(customer);

        var profileResponse = await customer.Client.GetMyCustomerProfileAsync();
        Assert.Equal(HttpStatusCode.OK, profileResponse.StatusCode);

        var scopedClientResponse = await scopedClient.GetMyCustomerProfileAsync();
        Assert.Equal(HttpStatusCode.Forbidden, scopedClientResponse.StatusCode);
    }

    [Fact]
    public async Task Reauthenticate_WhenUserIsRoleManager_ShouldNotBeAbleManageRolesWithScopedToken()
    {
        var roleManager = await _factory.CreateRoleManagerAsync();
        var roleName = await _factory.CreateRoleWithPermissionsAsync(Permissions.Orders.View);
        using var scopedClient = await _factory.CreateReauthenticatedClientAsync(roleManager);

        var grantResponse = await scopedClient.PostGrantPermissionAsync(roleName, Permissions.Orders.Create);

        Assert.Equal(HttpStatusCode.Forbidden, grantResponse.StatusCode);
        var storedPermissions = await _factory.GetPermissionsForRoleAsync(roleName);
        Assert.Equal(new[] { Permissions.Orders.View }, storedPermissions);
    }
}
