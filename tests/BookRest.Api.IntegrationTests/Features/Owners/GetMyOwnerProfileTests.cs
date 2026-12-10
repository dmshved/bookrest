using System.Net;
using System.Net.Http.Json;
using BookRest.Api.IntegrationTests.Infrastructure;
using BookRest.Application.Features.Owners.Common;
using BookRest.Domain.Constants;

namespace BookRest.Api.IntegrationTests.Features.Owners;

[Collection(IntegrationTestCollection.Name)]
public class GetMyOwnerProfileTests
{
    private readonly BookRestWebApplicationFactory _factory;

    public GetMyOwnerProfileTests(BookRestWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task GetMyOwnerProfile_WhenOwnerIsAuthenticated_ShouldReturn200AndReturnOwnerProfile()
    {
        var owner = await _factory.RegisterAuthenticatedOwnerAsync();

        var profileResponse = await owner.Client.GetMyOwnerProfileAsync();

        Assert.Equal(HttpStatusCode.OK, profileResponse.StatusCode);
        // Check profile data is the same as the owner data
        var profile = await profileResponse.Content.ReadFromJsonAsync<OwnerProfileResponseDto>();
        Assert.Equal(owner.AuthResponse.UserId, profile!.UserId);
        Assert.Equal(owner.Email, profile.Email);
        var storedOwner = await _factory.GetStoredOwnerByApplicationUserIdAsync(owner.AuthResponse.UserId);
        Assert.Equal(storedOwner!.UserName, profile.UserName);
    }

    [Fact]
    public async Task GetMyOwnerProfile_WhenSeveralOwnersExist_ShouldReturn200AndReturnCallerOwnerProfile()
    {
        var firstOwner = await _factory.RegisterAuthenticatedOwnerAsync();
        var seconOwner = await _factory.RegisterAuthenticatedOwnerAsync();

        var profileResponse = await firstOwner.Client.GetMyOwnerProfileAsync();

        var profile = await profileResponse.Content.ReadFromJsonAsync<OwnerProfileResponseDto>();
        Assert.Equal(firstOwner.AuthResponse.UserId, profile!.UserId);
        Assert.NotEqual(seconOwner.AuthResponse.UserId, profile.UserId);
    }

    [Fact]
    public async Task GetMyOwnerProfile_WhenOwnerProfileWasUpdated_ShouldReturnUpdatedProfile()
    {
        var owner = await _factory.RegisterAuthenticatedOwnerAsync();
        var newName = $"updatedName-{Guid.NewGuid()}";

        var updateResponse = await owner.Client.PutUpdateOwnerProfileAsync(userName: newName);
        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);

        var profileResponse = await owner.Client.GetMyOwnerProfileAsync();

        var profile = await profileResponse.Content.ReadFromJsonAsync<OwnerProfileResponseDto>();
        Assert.Equal(newName, profile!.UserName);
    }

    [Fact]
    public async Task GetMyOwnerProfile_WhenUnauthorized_ShouldReturn401Unauthorized()
    {
        var profileResponse = await _factory.CreateClient().GetMyOwnerProfileAsync();

        Assert.Equal(HttpStatusCode.Unauthorized, profileResponse.StatusCode);
    }

    [Fact]
    public async Task GetMyOwnerProfile_WhenUserIsCustomer_ShouldReturn403Forbidden()
    {
        var customer = await _factory.RegisterAuthenticatedCustomerAsync();

        var profileResponse = await customer.Client.GetMyOwnerProfileAsync();

        Assert.Equal(HttpStatusCode.Forbidden, profileResponse.StatusCode);
    }

    [Fact]
    public async Task GetMyOwnerProfile_WhenUserHasPermissionButNoOwnerProfile_ShouldReturn404NotFound()
    {
        var email = await _factory.CreateUserWithPermissionsAsync(Permissions.Owners.ViewSelf);
        var user = await _factory.LoginAuthenticatedUserAsync(email);

        var profileResponse = await user.Client.GetMyOwnerProfileAsync();

        Assert.Equal(HttpStatusCode.NotFound, profileResponse.StatusCode);
    }
}
