using System.Net;
using System.Net.Http.Json;
using BookRest.Api.IntegrationTests.Infrastructure;
using BookRest.Application.Features.Customers.Common;
using BookRest.Domain.Constants;

namespace BookRest.Api.IntegrationTests.Features.Customers;

[Collection(IntegrationTestCollection.Name)]
public class GetMyCustomerProfileTests
{
    private readonly BookRestWebApplicationFactory _factory;

    public GetMyCustomerProfileTests(BookRestWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task GetMyCustomerProfile_WhenCustomerIsAuthenticated_ShouldReturn200AndReturnCustomerProfile()
    {
        var customer = await _factory.RegisterAuthenticatedCustomerAsync();

        var profileResponse = await customer.Client.GetMyCustomerProfileAsync();

        Assert.Equal(HttpStatusCode.OK, profileResponse.StatusCode);
        // Check profile data is the same as the customer data
        var profile = await profileResponse.Content.ReadFromJsonAsync<CustomerProfileResponseDto>();
        Assert.Equal(customer.AuthResponse.UserId, profile!.UserId);
        Assert.Equal(customer.Email, profile.Email);
        var storedCustomer = await _factory.GetStoredCustomerByApplicationUserIdAsync(customer.AuthResponse.UserId);
        Assert.Equal(storedCustomer!.UserName, profile.UserName);
    }

    [Fact]
    public async Task GetMyCustomerProfile_WhenSeveralCustomersExist_ShouldReturn200AndReturnCallerCustomerProfile()
    {
        var firstCustomer = await _factory.RegisterAuthenticatedCustomerAsync();
        var secondCustomer = await _factory.RegisterAuthenticatedCustomerAsync();

        var profileResponse = await firstCustomer.Client.GetMyCustomerProfileAsync();

        var profile = await profileResponse.Content.ReadFromJsonAsync<CustomerProfileResponseDto>();
        Assert.Equal(firstCustomer.AuthResponse.UserId, profile!.UserId);
        Assert.NotEqual(secondCustomer.AuthResponse.UserId, profile.UserId);
    }

    [Fact]
    public async Task GetMyCustomerProfile_WhenCustomerProfileWasUpdated_ShouldReturnUpdatedProfile()
    {
        var customer = await _factory.RegisterAuthenticatedCustomerAsync();
        var newName = $"updatedName-{Guid.NewGuid()}";

        var updateResponse = await customer.Client.PutUpdateCustomerProfileAsync(userName: newName);
        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);

        var profileResponse = await customer.Client.GetMyCustomerProfileAsync();

        var profile = await profileResponse.Content.ReadFromJsonAsync<CustomerProfileResponseDto>();
        Assert.Equal(newName, profile!.UserName);
    }

    [Fact]
    public async Task GetMyCustomerProfile_WhenUnauthorized_ShouldReturn401Unauthorized()
    {
        var profileResponse = await _factory.CreateClient().GetMyCustomerProfileAsync();

        Assert.Equal(HttpStatusCode.Unauthorized, profileResponse.StatusCode);
    }

    [Fact]
    public async Task GetMyCustomerProfile_WhenUserIsOwner_ShouldReturn403Forbidden()
    {
        var owner = await _factory.RegisterAuthenticatedOwnerAsync();

        var profileResponse = await owner.Client.GetMyCustomerProfileAsync();

        Assert.Equal(HttpStatusCode.Forbidden, profileResponse.StatusCode);
    }

    [Fact]
    public async Task GetMyCustomerProfile_WhenUserHasPermissionButNoCustomerProfile_ShouldReturn404NotFound()
    {
        var email = await _factory.CreateUserWithPermissionsAsync(Permissions.Customers.ViewSelf);
        var user = await _factory.LoginAuthenticatedUserAsync(email);

        var profileResponse = await user.Client.GetMyCustomerProfileAsync();

        Assert.Equal(HttpStatusCode.NotFound, profileResponse.StatusCode);
    }
}
