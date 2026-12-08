using System.Net;
using System.Net.Http.Json;
using BookRest.Api.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using BookRest.Domain.Constants;

namespace BookRest.Api.IntegrationTests.Features.Customers;

[Collection(IntegrationTestCollection.Name)]
public class UpdateCustomerProfileTests
{
    private readonly BookRestWebApplicationFactory _factory;

    public UpdateCustomerProfileTests(BookRestWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task UpdateCustomerProfile_WhenValidRequest_ShouldUpdateCustomerProfileAndIdentityUserAndReturnOk()
    {
        var (httpClient, authResponse, _) = await _factory.RegisterAuthenticatedCustomerAsync();
        var newName = $"updated-{Guid.NewGuid()}";

        var updateCustomerProfileResponse = await httpClient.PutUpdateCustomerProfileAsync(newName);

        Assert.Equal(HttpStatusCode.OK, updateCustomerProfileResponse.StatusCode);
        var updatedCustomer = await _factory.GetStoredCustomerByApplicationUserIdAsync(authResponse.ApplicationUserId);
        Assert.Equal(newName, updatedCustomer!.UserName);
        Assert.Equal(newName, await _factory.GetStoredApplicationUserNameAsync(authResponse.ApplicationUserId));
    }

    [Fact]
    public async Task UpdateCustomerProfile_WhenNameIsTheSame_ShouldReturnOkAndUpdateNothing()
    {
        var (httpClient, authResponse, _) = await _factory.RegisterAuthenticatedCustomerAsync();
        var currentName = (await _factory.GetStoredCustomerByApplicationUserIdAsync(authResponse.ApplicationUserId))!.UserName;

        var updateCustomerProfileResponse = await httpClient.PutUpdateCustomerProfileAsync(currentName);

        Assert.Equal(HttpStatusCode.OK, updateCustomerProfileResponse.StatusCode);
        Assert.Equal(currentName, (await _factory.GetStoredCustomerByApplicationUserIdAsync(authResponse.ApplicationUserId))!.UserName);
    }

    [Fact]
    public async Task UpdateCustomerProfile_WhenUserNameIsAlreadyTaken_ShouldReturn400BadRequest()
    {
        // Register customer with predefined name
        var takenName = $"taken-{Guid.NewGuid()}";
        var registerResponse = await _factory.CreateClient().PostRegisterCustomerAsync(userName: takenName);
        Assert.Equal(HttpStatusCode.OK, registerResponse.StatusCode);
        // Register another customer
        var (httpClient, authResponse, _) = await _factory.RegisterAuthenticatedCustomerAsync();
        var originalName = (await _factory.GetStoredCustomerByApplicationUserIdAsync(authResponse.ApplicationUserId))!.UserName;

        var updateCustomerProfileResponse = await httpClient.PutUpdateCustomerProfileAsync(takenName);

        Assert.Equal(HttpStatusCode.BadRequest, updateCustomerProfileResponse.StatusCode);
        var problemDetails = await updateCustomerProfileResponse.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.Contains("DuplicateUserName", problemDetails!.Errors.Keys);
        // Check user name was not changed
        Assert.Equal(originalName, await _factory.GetStoredApplicationUserNameAsync(authResponse.ApplicationUserId));
        var storedCustomer = (await _factory.GetStoredCustomerByApplicationUserIdAsync(authResponse.ApplicationUserId))!;
        Assert.Equal(originalName, storedCustomer.UserName);
    }

    [Fact]
    public async Task UpdateCustomerProfile_WhenUserNameWasChanged_ShouldStillAllowLogin()
    {
        var (httpClient, _, email) = await _factory.RegisterAuthenticatedCustomerAsync();

        var updateCustomerProfileResponse = await httpClient.PutUpdateCustomerProfileAsync();
        Assert.Equal(HttpStatusCode.OK, updateCustomerProfileResponse.StatusCode);

        var loginResponse = await _factory.CreateClient().PostLoginAsync(email);
        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);
    }

    [Fact]
    public async Task UpdateCustomerProfile_WhenAccessTokenNotProvided_ShouldReturn401Unauthorized()
    {
        var updateCustomerProfileResponse = await _factory.CreateClient().PutUpdateCustomerProfileAsync();

        Assert.Equal(HttpStatusCode.Unauthorized, updateCustomerProfileResponse.StatusCode);
    }

    [Fact]
    public async Task UpdateCustomerProfile_WhenUserIsOwner_ShouldReturn403Forbidden()
    {
        var owner = await _factory.RegisterAuthenticatedOwnerAsync();

        var updateCustomerProfileResponse = await owner.Client.PutUpdateCustomerProfileAsync();

        Assert.Equal(HttpStatusCode.Forbidden, updateCustomerProfileResponse.StatusCode);
    }

    [Fact]
    public async Task UpdateCustomerProfile_WhenUserHasNoPermissions_ShouldReturn403Forbidden()
    {
        // Create a user with no permissions
        var email = await _factory.CreateUserWithPermissionsAsync();
        var authResponse = await _factory.LoginAuthenticatedUserAsync(email);

        var updateCustomerProfileResponse = await authResponse.Client.PutUpdateCustomerProfileAsync();

        Assert.Equal(HttpStatusCode.Forbidden, updateCustomerProfileResponse.StatusCode);
    }

    [Fact]
    public async Task UpdateCustomerProfile_WhenUserHasPermissionButNoCustomerProfile_ShouldReturn404NotFound()
    {
        var email = await _factory.CreateUserWithPermissionsAsync(Permissions.Customers.Edit);
        var authUser = await _factory.LoginAuthenticatedUserAsync(email);

        var updateCustomerProfileResponse = await authUser.Client.PutUpdateCustomerProfileAsync();

        Assert.Equal(HttpStatusCode.NotFound, updateCustomerProfileResponse.StatusCode);
    }

    [Theory]
    [InlineData("")] // User name is empty
    [InlineData("abc")] // User name is too short
    public async Task UpdateCustomerProfile_WhenUserNameIsInvalid_ShouldReturn400BadRequest(string userName)
    {
        var (httpClient, _, _) = await _factory.RegisterAuthenticatedCustomerAsync();

        var updateCustomerProfileResponse = await httpClient.PutUpdateCustomerProfileAsync(userName);

        Assert.Equal(HttpStatusCode.BadRequest, updateCustomerProfileResponse.StatusCode);
    }

    [Fact]
    public async Task UpdateCustomerProfile_WhenUserNameIsTooLong_ShouldReturn400BadRequest()
    {
        var tooLongName = new string('x', 51);

        var (httpClient, _, _) = await _factory.RegisterAuthenticatedCustomerAsync();

        var updateCustomerProfileResponse = await httpClient.PutUpdateCustomerProfileAsync(tooLongName);

        Assert.Equal(HttpStatusCode.BadRequest, updateCustomerProfileResponse.StatusCode);
    }
}
