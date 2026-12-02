using System.Net;
using System.Net.Http.Json;
using BookRest.Api.IntegrationTests.Common.Models;
using BookRest.Api.IntegrationTests.Common.Models.Emailing;
using BookRest.Api.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace BookRest.Api.IntegrationTests.Features.Authentication;

[Collection(IntegrationTestCollection.Name)]
public class ConfirmEmailChangeTests
{
    private readonly BookRestWebApplicationFactory _factory;
    private readonly HttpClient _httpClient;

    public ConfirmEmailChangeTests(BookRestWebApplicationFactory factory)
    {
        _factory = factory;
        _httpClient = factory.CreateClient();
    }

    private async Task<(AuthenticatedUser AuthUser, string NewEmail, EmailChangeLink EmailChangeLink)> RequestEmailChangeAsync(
        AuthenticatedUser? authUser = null, string? newEmail = null)
    {
        authUser ??= await _factory.RegisterAuthenticatedCustomerAsync();
        newEmail ??= $"{Guid.NewGuid()}@gmail.com";

        var emailChangeResponse = await authUser.Client.PostRequestEmailChangeAsync(newEmail);
        Assert.Equal(HttpStatusCode.OK, emailChangeResponse.StatusCode);

        var emailChangeLink = _factory.EmailChangeEmailsSentTo(newEmail).Single().GetEmailChangeLink();

        return (authUser, newEmail, emailChangeLink);
    }

    [Fact]
    public async Task ConfirmEmailChange_WhenValidLink_ShouldChangeEmail()
    {
        var (authUser, newEmail, changeLink) = await RequestEmailChangeAsync();

        var confirmEmailChangeResponse = await _httpClient
            .PostConfirmEmailChangeAsync(changeLink.ApplicationUserId, changeLink.NewEmail, changeLink.ChangeToken);

        Assert.Equal(HttpStatusCode.OK, confirmEmailChangeResponse.StatusCode);

        // Check identity user email was updated
        var storedEmail = await _factory.GetStoredApplicationUserEmailAsync(authUser.AuthResponse.ApplicationUserId);
        Assert.Equal(newEmail, storedEmail);
        // Check new email was confirmed
        Assert.True(await _factory.IsEmailConfirmedAsync(newEmail));
        var storedCustomer = await _factory.GetStoredCustomerByApplicationUserIdAsync(authUser.AuthResponse.ApplicationUserId);
        Assert.Equal(newEmail.ToUpperInvariant(), storedCustomer!.Email.Value);
        // Check user can login with new email
        var firstLoginResponse = await _httpClient.PostLoginAsync(newEmail);
        Assert.Equal(HttpStatusCode.OK, firstLoginResponse.StatusCode);
        // Check user cannot login with old email
        var secondLoginResponse = await _httpClient.PostLoginAsync(authUser.Email);
        Assert.Equal(HttpStatusCode.Unauthorized, secondLoginResponse.StatusCode);
    }

    [Fact]
    public async Task ConfirmEmailChange_WhenUserIsOwner_ShouldChangeEmail()
    {
        var authOwner = await _factory.RegisterAuthenticatedOwnerAsync();
        var (_, newEmail, changeLink) = await RequestEmailChangeAsync(authOwner);

        var confirmEmailChangeResponse = await _httpClient
            .PostConfirmEmailChangeAsync(changeLink.ApplicationUserId, changeLink.NewEmail, changeLink.ChangeToken);

        Assert.Equal(HttpStatusCode.OK, confirmEmailChangeResponse.StatusCode);

        var storedOwner = await _factory.GetStoredOwnerByApplicationUserIdAsync(authOwner.AuthResponse.ApplicationUserId);
        Assert.Equal(newEmail.ToUpperInvariant(), storedOwner!.Email.Value);
    }

    [Fact]
    public async Task ConfirmEmailChange_WhenEmailChangeLinkIsUsedTwice_ShouldReturn400BadRequestOnTheSecondTry()
    {
        var (_, _, changeLink) = await RequestEmailChangeAsync();

        var firstConfirmEmailChangeResponse = await _httpClient
            .PostConfirmEmailChangeAsync(changeLink.ApplicationUserId, changeLink.NewEmail, changeLink.ChangeToken);

        var secondConfirmEmailChangeResponse = await _httpClient
            .PostConfirmEmailChangeAsync(changeLink.ApplicationUserId, changeLink.NewEmail, changeLink.ChangeToken);

        Assert.Equal(HttpStatusCode.OK, firstConfirmEmailChangeResponse.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, secondConfirmEmailChangeResponse.StatusCode);
    }

    [Fact]
    public async Task ConfirmEmailChange_WhenEmailChangeTokenWasUsedForAnotherEmail_ShouldReturn400BadRequest()
    {
        var (authUser, _, changeLink) = await RequestEmailChangeAsync();
        var otherAddress = $"{Guid.NewGuid()}@gmail.com";

        // Change email token is bound to the email it was generated for
        var confirmEmailChangeResponse = await _httpClient
            .PostConfirmEmailChangeAsync(changeLink.ApplicationUserId, otherAddress, changeLink.ChangeToken);

        Assert.Equal(HttpStatusCode.BadRequest, confirmEmailChangeResponse.StatusCode);
        var problemDetails = await confirmEmailChangeResponse.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.Contains("InvalidToken", problemDetails!.Errors.Keys);
        // Check the user email was not changed
        Assert.Equal(authUser.Email, await _factory.GetStoredApplicationUserEmailAsync(authUser.AuthResponse.ApplicationUserId));
    }

    [Fact]
    public async Task ConfirmEmailChange_WhenEmailChangeTokenBelongsToAnotherUser_ShouldReturn400BadRequestAndChangeNothing()
    {
        var (_, _, firstChangeLink) = await RequestEmailChangeAsync();
        var (secondAuthUser, _, secondChangeLink) = await RequestEmailChangeAsync();

        // Use first user's change email token with second user's id
        var confirmEmailChangeResponse = await _httpClient
            .PostConfirmEmailChangeAsync(secondChangeLink.ApplicationUserId, firstChangeLink.NewEmail, firstChangeLink.ChangeToken);

        Assert.Equal(HttpStatusCode.BadRequest, confirmEmailChangeResponse.StatusCode);
        var problemDetails = await confirmEmailChangeResponse.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        // Check second user's email was not changed
        Assert.Equal(secondAuthUser.Email, await _factory.GetStoredApplicationUserEmailAsync(secondAuthUser.AuthResponse.ApplicationUserId));
    }

    [Fact]
    public async Task ConfirmEmailChange_WhenEmailChangeTokenIsCorrupted_ShouldReturn400BadRequestAndChangeNothing()
    {
        var (authUser, _, changeLink) = await RequestEmailChangeAsync();
        var corruptedToken = changeLink.ChangeToken + "x";

        var confirmEmailChangeResponse = await _httpClient
            .PostConfirmEmailChangeAsync(changeLink.ApplicationUserId, changeLink.NewEmail, corruptedToken);

        Assert.Equal(HttpStatusCode.BadRequest, confirmEmailChangeResponse.StatusCode);
        // Check user's email was not changed
        Assert.Equal(authUser.Email, await _factory.GetStoredApplicationUserEmailAsync(authUser.AuthResponse.ApplicationUserId));
    }

    [Fact]
    public async Task ConfirmEmailChange_WhenEmailAddressWasTakenAfterRequest_ShouldReturn400BadRequestAndChangeNothing()
    {
        var (authUser, newEmail, changeLink) = await RequestEmailChangeAsync();

        // Another user registers between the email change request and confirm email change click
        var registerResponse = await _httpClient.PostRegisterCustomerAsync(email: newEmail);
        Assert.Equal(HttpStatusCode.OK, registerResponse.StatusCode);

        var confirmEmailChangeResponse = await _httpClient
            .PostConfirmEmailChangeAsync(changeLink.ApplicationUserId, changeLink.NewEmail, changeLink.ChangeToken);

        Assert.Equal(HttpStatusCode.BadRequest, confirmEmailChangeResponse.StatusCode);
        var problemDetails = await confirmEmailChangeResponse.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.Contains("DuplicateEmail", problemDetails!.Errors.Keys);
        // Check user's email was not changed
        Assert.Equal(authUser.Email, await _factory.GetStoredApplicationUserEmailAsync(authUser.AuthResponse.ApplicationUserId));
        var storedCustomer = await _factory.GetStoredCustomerByApplicationUserIdAsync(authUser.AuthResponse.ApplicationUserId);
        Assert.Equal(authUser.Email.ToUpperInvariant(), storedCustomer!.Email.Value);
    }

    [Fact]
    public async Task ConfirmEmailChange_WhenEmailChangeIsSuccessfull_ShouldSendFutureEmailsToNewEmail()
    {
        var (authUser, newEmail, changeLink) = await RequestEmailChangeAsync();
        await _httpClient.PostConfirmEmailChangeAsync(changeLink.ApplicationUserId, changeLink.NewEmail, changeLink.ChangeToken);

        // Request a forgot password email to the new email and old email
        await _httpClient.PostForgotPasswordAsync(newEmail);
        await _httpClient.PostForgotPasswordAsync(authUser.Email);

        Assert.Single(_factory.PasswordResetEmailsSentTo(newEmail));
        Assert.Empty(_factory.PasswordResetEmailsSentTo(authUser.Email));
    }

    [Theory]
    [InlineData("", "some-token")] // Empty email
    [InlineData("not-an-email", "some-token")] // Invalid email format
    [InlineData("validemail@gmail.com", "")] // Empty token
    public async Task ConfirmEmailChange_WhenRequestIsInvalid_ShouldReturn400BadRequest(string newEmail, string changeToken)
    {
        var confirmEmailChangeResponse = await _httpClient.PostConfirmEmailChangeAsync(Guid.NewGuid(), newEmail, changeToken);

        Assert.Equal(HttpStatusCode.BadRequest, confirmEmailChangeResponse.StatusCode);
    }

    [Fact]
    public async Task ConfirmEmailChange_WhenEmptyUserId_ShouldReturn400BadRequest()
    {
        var confirmEmailChangeResponse = await _httpClient.PostConfirmEmailChangeAsync(Guid.Empty, "some@gmail.com", "some-token");

        Assert.Equal(HttpStatusCode.BadRequest, confirmEmailChangeResponse.StatusCode);
    }

    [Fact]
    public async Task ConfirmEmailChange_WhenUserDoesNotExists_ShouldReturn404NotFound()
    {
        var confirmEmailChangeResponse = await _httpClient.PostConfirmEmailChangeAsync(Guid.NewGuid(), "some@gmail.com", "some-token");

        Assert.Equal(HttpStatusCode.NotFound, confirmEmailChangeResponse.StatusCode);
    }
}
