using System.Net;
using System.Net.Http.Json;
using BookRest.Api.IntegrationTests.Common.Models;
using BookRest.Api.IntegrationTests.Infrastructure;
using BookRest.Application.Features.Customers.Common;
using BookRest.Domain.Constants;

namespace BookRest.Api.IntegrationTests.Features.Customers;

[Collection(IntegrationTestCollection.Name)]
public class GetCustomerProfileByIdTests
{
    private readonly BookRestWebApplicationFactory _factory;

    public GetCustomerProfileByIdTests(BookRestWebApplicationFactory factory)
    {
        _factory = factory;
    }

    // add private method helper CreateCustomerViewerAsync(), not a separate extension method

    private async Task<AuthenticatedUser> CreateCustomerViewerAsync()
    {
        var email = await _factory.CreateUserWithPermissionsAsync(Permissions.Customers.View);
        return await _factory.LoginAuthenticatedUserAsync(email);
    }

    [Fact]
    public async Task GetCustomerProfileById_WhenViewerReadsCustomer_ShouldReturn200AndReturnCustomerProfile()
    {
        var viewer = await CreateCustomerViewerAsync();
        var customer = await _factory.RegisterAuthenticatedCustomerAsync();

        var profileResponse = await viewer.Client.GetCustomerProfileByIdAsync(customer.AuthResponse.UserId);

        Assert.Equal(HttpStatusCode.OK, profileResponse.StatusCode);
        var profile = await profileResponse.Content.ReadFromJsonAsync<CustomerProfileResponseDto>();
        Assert.Equal(customer.AuthResponse.UserId, profile!.UserId);
        Assert.Equal(customer.Email, profile.Email);
    }

    [Fact]
    public async Task GetCustomerProfileById_WhenViewerIsCustomer_ShouldReturn403Forbidden()
    {
        var viewer = await _factory.RegisterAuthenticatedCustomerAsync();
        var customer = await _factory.RegisterAuthenticatedCustomerAsync();

        var profileResponse = await viewer.Client.GetCustomerProfileByIdAsync(customer.AuthResponse.UserId);

        Assert.Equal(HttpStatusCode.Forbidden, profileResponse.StatusCode);
    }

    [Fact]
    public async Task GetCustomerProfileById_WhenReadsItsOwnProfileWithoutPermission_ShouldReturn403Forbidden()
    {
        var customer = await _factory.RegisterAuthenticatedCustomerAsync();

        var profileResponse = await customer.Client.GetCustomerProfileByIdAsync(customer.AuthResponse.UserId);

        // It should be forbidden since '/customers/me' is the way to view your own profile
        Assert.Equal(HttpStatusCode.Forbidden, profileResponse.StatusCode);
    }

    [Fact]
    public async Task GetCustomerProfileById_WhenCallerIsNotAuthenticated_ShouldReturn401Unauthorized()
    {
        var customer = await _factory.RegisterAuthenticatedCustomerAsync();

        var profileResponse = await _factory.CreateClient().GetCustomerProfileByIdAsync(customer.AuthResponse.UserId);

        Assert.Equal(HttpStatusCode.Unauthorized, profileResponse.StatusCode);
    }

    [Fact]
    public async Task GetCustomerProfileById_WhenCustomerDoesNotExists_ShouldReturn404NotFound()
    {
        var viewer = await CreateCustomerViewerAsync();
        var randomId = Guid.NewGuid();

        // Provide the random user id
        var profileResponse = await viewer.Client.GetCustomerProfileByIdAsync(randomId);

        Assert.Equal(HttpStatusCode.NotFound, profileResponse.StatusCode);
    }

    [Fact]
    public async Task GetCustomerProfileById_WhenUserIdBelongsToOwner_ShouldReturn404NotFound()
    {
        var viewer = await CreateCustomerViewerAsync();
        var owner = await _factory.RegisterAuthenticatedOwnerAsync();

        var profileResponse = await viewer.Client.GetCustomerProfileByIdAsync(owner.AuthResponse.UserId);

        Assert.Equal(HttpStatusCode.NotFound, profileResponse.StatusCode);
    }

    [Fact]
    public async Task GetCustomerProfileById_WhenViewerHasNoCustomerProfile_ShouldReturn200AndReturnCustomerProfile()
    {
        // Viewer has no customer profile but should read other customers profiles without errors
        var viewer = await CreateCustomerViewerAsync();
        var customer = await _factory.RegisterAuthenticatedCustomerAsync();

        var profileResponse = await viewer.Client.GetCustomerProfileByIdAsync(customer.AuthResponse.UserId);

        Assert.Equal(HttpStatusCode.OK, profileResponse.StatusCode);
    }

    [Fact]
    public async Task GetCustomerProfileById_WhenUserIdIsNotGuid_ShouldReturn404NotFound()
    {
        var viewer = await CreateCustomerViewerAsync();

        // Make a request with non guid user id
        // The output should be 404 since the route constraint '{userId:guid}' doesn't match
        var profileResponse = await viewer.Client.GetAsync("/api/v1/customers/not-a-guid");

        Assert.Equal(HttpStatusCode.NotFound, profileResponse.StatusCode);
    }

    [Fact]
    public async Task GetCustomerProfileById_WhenEmailWasChanged_ShouldReturn200AndReturnUpdatedProfile()
    {
        var viewer = await CreateCustomerViewerAsync();
        var customer = await _factory.RegisterAuthenticatedCustomerAsync();
        var newEmail = $"{Guid.NewGuid()}@gmail.com";
        // Update email
        var emailRequestResponse = await customer.Client.PostRequestEmailChangeAsync(newEmail);
        Assert.Equal(HttpStatusCode.OK, emailRequestResponse.StatusCode);
        var changeLink = _factory.EmailChangeEmailsSentTo(newEmail).Single().GetEmailChangeLink();
        var emailChangeResponse = await _factory.CreateClient().PostConfirmEmailChangeAsync(
            changeLink.UserId, changeLink.NewEmail, changeLink.ChangeToken);
        Assert.Equal(HttpStatusCode.OK, emailChangeResponse.StatusCode);

        // Check updated customer profile
        var profileResponse = await viewer.Client.GetCustomerProfileByIdAsync(customer.AuthResponse.UserId);

        var profile = await profileResponse.Content.ReadFromJsonAsync<CustomerProfileResponseDto>();
        Assert.Equal(newEmail, profile!.Email);
    }
}
