using System.Net;
using System.Net.Http.Json;
using BookRest.Api.IntegrationTests.Common.Models;
using BookRest.Api.IntegrationTests.Infrastructure;
using BookRest.Api.IntegrationTests.Infrastructure.Helpers;
using BookRest.Application.Features.Owners.Common;
using BookRest.Domain.Constants;

namespace BookRest.Api.IntegrationTests.Features.Owners;

[Collection(IntegrationTestCollection.Name)]
public class GetOwnerProfileByIdTests
{
    private readonly BookRestWebApplicationFactory _factory;

    public GetOwnerProfileByIdTests(BookRestWebApplicationFactory factory)
    {
        _factory = factory;
    }

    private async Task<AuthenticatedUser> CreateOwnerViewerAsync()
    {
        var email = await _factory.CreateUserWithPermissionsAsync(Permissions.Owners.View);
        return await _factory.LoginAuthenticatedUserAsync(email);
    }

    [Fact]
    public async Task GetOwnerProfileById_WhenViewerReadsAnotherOwner_ShouldReturn200AndReturnOwnerProfile()
    {
        var viewer = await CreateOwnerViewerAsync();
        var owner = await _factory.RegisterAuthenticatedOwnerAsync();

        var profileResponse = await viewer.Client.GetOwnerProfileByIdAsync(owner.AuthResponse.UserId);

        Assert.Equal(HttpStatusCode.OK, profileResponse.StatusCode);
        var profile = await profileResponse.Content.ReadFromJsonAsync<OwnerProfileResponseDto>();
        Assert.Equal(owner.AuthResponse.UserId, profile!.UserId);
        Assert.Equal(owner.Email, profile.Email);
    }

    [Fact]
    public async Task GetOwnerProfileById_WhenViewerIsOwner_ShouldReturn403Forbidden()
    {
        var viewer = await _factory.RegisterAuthenticatedOwnerAsync();
        var owner = await _factory.RegisterAuthenticatedOwnerAsync();

        var profileResponse = await viewer.Client.GetOwnerProfileByIdAsync(owner.AuthResponse.UserId);

        Assert.Equal(HttpStatusCode.Forbidden, profileResponse.StatusCode);
    }

    [Fact]
    public async Task GetOwnerProfileById_WhenReadsItsOwnProfileWithoutPermission_ShouldReturn403Forbidden()
    {
        var owner = await _factory.RegisterAuthenticatedOwnerAsync();

        var profileResponse = await owner.Client.GetOwnerProfileByIdAsync(owner.AuthResponse.UserId);

        // It should be forbidden since '/owners/me' is the way to view your own profile
        Assert.Equal(HttpStatusCode.Forbidden, profileResponse.StatusCode);
    }

    [Fact]
    public async Task GetOwnerProfileById_WhenCallerIsNotAuthenticated_ShouldReturn401Unauthorized()
    {
        var owner = await _factory.RegisterAuthenticatedOwnerAsync();

        var profileResponse = await _factory.CreateClient().GetOwnerProfileByIdAsync(owner.AuthResponse.UserId);

        Assert.Equal(HttpStatusCode.Unauthorized, profileResponse.StatusCode);
    }

    [Fact]
    public async Task GetOwnerProfileById_WhenOwnerDoesNotExists_ShouldReturn404NotFound()
    {
        var viewer = await CreateOwnerViewerAsync();
        var randomId = Guid.NewGuid();

        // Provide the random user id
        var profileResponse = await viewer.Client.GetOwnerProfileByIdAsync(randomId);

        Assert.Equal(HttpStatusCode.NotFound, profileResponse.StatusCode);
    }

    [Fact]
    public async Task GetOwnerProfileById_WhenUserIdBelongsToCustomer_ShouldReturn404NotFound()
    {
        var viewer = await CreateOwnerViewerAsync();
        var customer = await _factory.RegisterAuthenticatedCustomerAsync();

        var profileResponse = await viewer.Client.GetOwnerProfileByIdAsync(customer.AuthResponse.UserId);

        Assert.Equal(HttpStatusCode.NotFound, profileResponse.StatusCode);
    }

    [Fact]
    public async Task GetOwnerProfileById_WhenViewerHasNoOwnerProfile_ShouldReturn200AndReturnOwnerProfile()
    {
        // Viewer has no owner profile but should read other owners profiles without errors
        var viewer = await CreateOwnerViewerAsync();
        var owner = await _factory.RegisterAuthenticatedOwnerAsync();

        var profileResponse = await viewer.Client.GetOwnerProfileByIdAsync(owner.AuthResponse.UserId);

        Assert.Equal(HttpStatusCode.OK, profileResponse.StatusCode);
    }

    [Fact]
    public async Task GetOwnerProfileById_WhenUserIdIsNotGuid_ShouldReturn404NotFound()
    {
        var viewer = await CreateOwnerViewerAsync();

        // Make a request with non guid user id
        // The output should be 404 since the route constraint '{userId:guid}' doesn't match
        var profileResponse = await viewer.Client.GetAsync("/api/v1/owners/not-a-guid");

        Assert.Equal(HttpStatusCode.NotFound, profileResponse.StatusCode);
    }

    [Fact]
    public async Task GetOwnerProfileById_WhenEmailWasChanged_ShouldReturn200AndReturnUpdatedProfile()
    {
        var viewer = await CreateOwnerViewerAsync();
        var owner = await _factory.RegisterAuthenticatedOwnerAsync();
        var newEmail = TestDataGenerator.GenerateEmailAddress();
        // Update email
        var emailRequestResponse = await owner.Client.PostRequestEmailChangeAsync(newEmail);
        Assert.Equal(HttpStatusCode.OK, emailRequestResponse.StatusCode);
        var changeLink = _factory.EmailChangeEmailsSentTo(newEmail).Single().GetEmailChangeLink();
        var emailChangeResponse = await _factory.CreateClient().PostConfirmEmailChangeAsync(
            changeLink.UserId, changeLink.NewEmail, changeLink.ChangeToken);
        Assert.Equal(HttpStatusCode.OK, emailChangeResponse.StatusCode);

        // Check updated owner profile
        var profileResponse = await viewer.Client.GetOwnerProfileByIdAsync(owner.AuthResponse.UserId);

        var profile = await profileResponse.Content.ReadFromJsonAsync<OwnerProfileResponseDto>();
        Assert.Equal(newEmail, profile!.Email);
    }
}
