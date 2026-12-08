using System.Net;
using System.Net.Http.Json;
using BookRest.Api.IntegrationTests.Infrastructure;
using BookRest.Domain.Constants;
using Microsoft.AspNetCore.Mvc;

namespace BookRest.Api.IntegrationTests.Features.Owners;

[Collection(IntegrationTestCollection.Name)]
public class UpdateOwnerProfileTests
{
    private readonly BookRestWebApplicationFactory _factory;

    public UpdateOwnerProfileTests(BookRestWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task UpdateOwnerProfile_WhenValidRequest_ShouldUpdateOwnerProfileAndIdentityUserAndReturnOk()
    {
        var (httpClient, authResponse, _) = await _factory.RegisterAuthenticatedOwnerAsync();
        var newName = $"updated-{Guid.NewGuid()}";

        var updateOwnerProfileResponse = await httpClient.PutUpdateOwnerProfileAsync(newName);

        Assert.Equal(HttpStatusCode.OK, updateOwnerProfileResponse.StatusCode);
        var updatedOwner = await _factory.GetStoredOwnerByApplicationUserIdAsync(authResponse.ApplicationUserId);
        Assert.Equal(newName, updatedOwner!.UserName);
        Assert.Equal(newName, await _factory.GetStoredApplicationUserNameAsync(authResponse.ApplicationUserId));
    }

    [Fact]
    public async Task UpdateOwnerProfile_WhenNameIsTheSame_ShouldReturnOkAndUpdateNothing()
    {
        var (httpClient, authResponse, _) = await _factory.RegisterAuthenticatedOwnerAsync();
        var currentName = (await _factory.GetStoredOwnerByApplicationUserIdAsync(authResponse.ApplicationUserId))!.UserName;

        var updateOwnerProfileResponse = await httpClient.PutUpdateOwnerProfileAsync(currentName);

        Assert.Equal(HttpStatusCode.OK, updateOwnerProfileResponse.StatusCode);
        Assert.Equal(currentName, (await _factory.GetStoredOwnerByApplicationUserIdAsync(authResponse.ApplicationUserId))!.UserName);
    }

    [Fact]
    public async Task UpdateOwnerProfile_WhenUserNameIsAlreadyTaken_ShouldReturn400BadRequest()
    {
        // Register owner with predefined name
        var takenName = $"taken-{Guid.NewGuid()}";
        var registerRespone = await _factory.CreateClient().PostRegisterOwnerAsync(userName: takenName);
        Assert.Equal(HttpStatusCode.OK, registerRespone.StatusCode);
        // Register another owner
        var (httpClient, authResponse, _) = await _factory.RegisterAuthenticatedOwnerAsync();
        var originalName = (await _factory.GetStoredOwnerByApplicationUserIdAsync(authResponse.ApplicationUserId))!.UserName;

        var updateOwnerProfileResponse = await httpClient.PutUpdateOwnerProfileAsync(takenName);

        Assert.Equal(HttpStatusCode.BadRequest, updateOwnerProfileResponse.StatusCode);
        var problemDetails = await updateOwnerProfileResponse.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.Contains("DuplicateUserName", problemDetails!.Errors.Keys);
        // Check user name was not changed
        Assert.Equal(originalName, await _factory.GetStoredApplicationUserNameAsync(authResponse.ApplicationUserId));
        var storedOwner = (await _factory.GetStoredOwnerByApplicationUserIdAsync(authResponse.ApplicationUserId))!;
        Assert.Equal(originalName, storedOwner.UserName);
    }

    [Fact]
    public async Task UpdateOwnerProfile_WhenUserNameWasChanged_ShouldStillAllowLogin()
    {
        var (httpClient, _, email) = await _factory.RegisterAuthenticatedOwnerAsync();

        var updateOwnerProfileResponse = await httpClient.PutUpdateOwnerProfileAsync();
        Assert.Equal(HttpStatusCode.OK, updateOwnerProfileResponse.StatusCode);

        var loginResponse = await _factory.CreateClient().PostLoginAsync(email);
        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);
    }

    [Fact]
    public async Task UpdateOwnerProfile_WhenAccessTokenNotProvided_ShouldReturn401Unauthorized()
    {
        var updateOwnerProfileResponse = await _factory.CreateClient().PutUpdateOwnerProfileAsync();

        Assert.Equal(HttpStatusCode.Unauthorized, updateOwnerProfileResponse.StatusCode);
    }

    [Fact]
    public async Task UpdateOwnerProfile_WhenUserIsCustomer_ShouldReturn403Forbidden()
    {
        var customer = await _factory.RegisterAuthenticatedCustomerAsync();

        var updateOwnerProfileResponse = await customer.Client.PutUpdateOwnerProfileAsync();

        Assert.Equal(HttpStatusCode.Forbidden, updateOwnerProfileResponse.StatusCode);
    }

    [Fact]
    public async Task UpdateOwnerProfile_WhenUserHasNoPermissions_ShouldReturn403Forbidden()
    {
        // Create a user with no permissions
        var email = await _factory.CreateUserWithPermissionsAsync();
        var authResponse = await _factory.LoginAuthenticatedUserAsync(email);

        var updateOwnerProfileResponse = await authResponse.Client.PutUpdateOwnerProfileAsync();

        Assert.Equal(HttpStatusCode.Forbidden, updateOwnerProfileResponse.StatusCode);
    }

    [Fact]
    public async Task UpdateOwnerProfile_WhenUserHasPermissionButNoOwnerProfile_ShouldReturn404NotFound()
    {
        var email = await _factory.CreateUserWithPermissionsAsync(Permissions.Owners.Edit);
        var authUser = await _factory.LoginAuthenticatedUserAsync(email);

        var updateOwnerProfileResponse = await authUser.Client.PutUpdateOwnerProfileAsync();

        Assert.Equal(HttpStatusCode.NotFound, updateOwnerProfileResponse.StatusCode);
    }

    [Theory]
    [InlineData("")] // User name is empty
    [InlineData("abc")] // User name is too short
    public async Task UpdateOwnerProfile_WhenUserNameIsInvalid_ShouldReturn400BadRequest(string userName)
    {
        var (httpClient, _, _) = await _factory.RegisterAuthenticatedOwnerAsync();

        var updateOwnerProfileResponse = await httpClient.PutUpdateOwnerProfileAsync(userName);

        Assert.Equal(HttpStatusCode.BadRequest, updateOwnerProfileResponse.StatusCode);
    }

    [Fact]
    public async Task UpdateOwnerProfile_WhenUserNameIsTooLong_ShouldReturn400BadRequest()
    {
        var tooLongName = new string('x', 51);

        var (httpClient, _, _) = await _factory.RegisterAuthenticatedOwnerAsync();

        var updateOwnerProfileResponse = await httpClient.PutUpdateOwnerProfileAsync(tooLongName);

        Assert.Equal(HttpStatusCode.BadRequest, updateOwnerProfileResponse.StatusCode);
    }
}
