using System.Net;
using System.Net.Http.Json;
using BookRest.Api.IntegrationTests.Infrastructure;
using BookRest.Api.IntegrationTests.Infrastructure.Helpers;
using BookRest.Api.Options;
using BookRest.Application.Common.Errors;
using BookRest.Domain.Shared;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Moq;

namespace BookRest.Api.IntegrationTests.Features.Account;

[Collection(IntegrationTestCollection.Name)]
public class RequestEmailChangeTests
{
    private readonly BookRestWebApplicationFactory _factory;

    public RequestEmailChangeTests(BookRestWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task RequestEmailChange_WhenValidRequest_ShouldReturnOkAndSendEmailChangeLinkToTheNewAddress()
    {
        var authCustomer = await _factory.RegisterAuthenticatedCustomerAsync();
        var newEmail = TestDataGenerator.GenerateEmailAddress();
        var clientOptions = _factory.Services.GetRequiredService<IOptions<ClientOptions>>();
        var expectedConfirmEmailPageUrl = clientOptions.Value.ConfirmEmailChangeUrl;

        var emailChangeResponse = await authCustomer.Client.PostRequestEmailChangeAsync(newEmail);

        Assert.Equal(HttpStatusCode.OK, emailChangeResponse.StatusCode);
        var emailChangeLink = Assert.Single(_factory.EmailChangeEmailsSentTo(newEmail)).GetEmailChangeLink();
        Assert.Equal(expectedConfirmEmailPageUrl, emailChangeLink.PageUrl);
        Assert.Equal(authCustomer.AuthResponse.UserId, emailChangeLink.UserId);
        Assert.Equal(newEmail, emailChangeLink.NewEmail);
        Assert.False(string.IsNullOrWhiteSpace(emailChangeLink.ChangeToken));
    }

    [Fact]
    public async Task RequestEmailChange_WhenValidRequest_ShouldChangeNothingBeforeConfirmation()
    {
        var authCustomer = await _factory.RegisterAuthenticatedCustomerAsync();
        var newEmail = TestDataGenerator.GenerateEmailAddress();

        var emailChangeResponse = await authCustomer.Client.PostRequestEmailChangeAsync(newEmail);

        // Check if customer has its old email after email change request
        Assert.Equal(authCustomer.Email, await _factory.GetStoredApplicationUserEmailAsync(authCustomer.AuthResponse.UserId));

        // Check user email was not changed right after email change request
        var customer = await _factory.GetStoredCustomerByApplicationUserIdAsync(authCustomer.AuthResponse.UserId);
        Assert.Equal(authCustomer.Email.ToUpperInvariant(), customer!.Email.Value);

        // Check user can login with its old email
        var firstLoginResponse = await _factory.CreateClient().PostLoginAsync(authCustomer.Email);
        Assert.Equal(HttpStatusCode.OK, firstLoginResponse.StatusCode);

        // Check user cannot login with new email before it was confirmed
        var secondLoginResponse = await _factory.CreateClient().PostLoginAsync(newEmail);
        Assert.Equal(HttpStatusCode.Unauthorized, secondLoginResponse.StatusCode);
    }

    [Fact]
    public async Task RequestEmailChange_WhenWrongCurrentPassword_ShouldReturn400BadRequestAndSendNothing()
    {
        var authCustomer = await _factory.RegisterAuthenticatedCustomerAsync();
        var newEmail = TestDataGenerator.GenerateEmailAddress();

        var emailChangeResponse = await authCustomer.Client.PostRequestEmailChangeAsync(newEmail, "InvalidPassword1!");

        Assert.Equal(HttpStatusCode.BadRequest, emailChangeResponse.StatusCode);

        var problemDetails = await emailChangeResponse.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.Contains("Identity.InvalidCurrentPassword", problemDetails!.Errors.Keys);
        Assert.Empty(_factory.EmailChangeEmailsSentTo(newEmail));
    }

    [Fact]
    public async Task RequestEmailChange_WhenNewEmailIsSameAsCurrent_ShouldReturn400BadRequestAndSendNothing()
    {
        var authCustomer = await _factory.RegisterAuthenticatedCustomerAsync();

        var emailChangeResponse = await authCustomer.Client.PostRequestEmailChangeAsync(authCustomer.Email);

        Assert.Equal(HttpStatusCode.BadRequest, emailChangeResponse.StatusCode);

        var problemDetails = await emailChangeResponse.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.Contains("Identity.NewEmailSameAsCurrent", problemDetails!.Errors.Keys);
        Assert.Empty(_factory.EmailChangeEmailsSentTo(authCustomer.Email));
    }

    [Fact]
    public async Task RequestEmailChange_WhenNewEmailIsAlreadyTaken_ShouldReturn409ConflictAndSendNothing()
    {
        var takenEmail = await _factory.CreateClient().RegisterCustomerAsync();
        var authCustomer = await _factory.RegisterAuthenticatedCustomerAsync();

        var emailChangeResponse = await authCustomer.Client.PostRequestEmailChangeAsync(takenEmail);

        Assert.Equal(HttpStatusCode.Conflict, emailChangeResponse.StatusCode);
        Assert.Empty(_factory.EmailChangeEmailsSentTo(takenEmail));
    }

    [Fact]
    public async Task RequestEmailChange_WhenWrongCurrentPasswordAndEmailIsAlreadyTaken_ShouldReturn400BadRequestAndSendNothing()
    {
        var takenEmail = await _factory.CreateClient().RegisterCustomerAsync();
        var authCustomer = await _factory.RegisterAuthenticatedCustomerAsync();

        var emailChangeResponse = await authCustomer.Client.PostRequestEmailChangeAsync(takenEmail, "InvalidPassword1!");

        Assert.Equal(HttpStatusCode.BadRequest, emailChangeResponse.StatusCode);
        Assert.Empty(_factory.EmailChangeEmailsSentTo(takenEmail));
    }

    [Theory]
    [InlineData("", "Password1!")] // Empty email
    [InlineData("not-an-email", "Password1!")] // Invalid email format
    [InlineData("invalid@gmail", "Password1!")] // Invalid email format
    [InlineData("valid@gmail.com", "")] // Empty password
    public async Task RequestEmailChange_WhenRequestIsInvalid_ShouldReturn400BadRequest(string newEmail, string currentPassword)
    {
        var authCustomer = await _factory.RegisterAuthenticatedCustomerAsync();

        var emailChangeResponse = await authCustomer.Client.PostRequestEmailChangeAsync(newEmail, currentPassword);

        Assert.Equal(HttpStatusCode.BadRequest, emailChangeResponse.StatusCode);
    }

    [Fact]
    public async Task RequestEmailChange_WhenAccessTokenWasNotProvided_ShouldReturn401Unauthorized()
    {
        var newEmail = TestDataGenerator.GenerateEmailAddress();

        var emailChangeResponse = await _factory.CreateClient().PostRequestEmailChangeAsync(newEmail);

        Assert.Equal(HttpStatusCode.Unauthorized, emailChangeResponse.StatusCode);
    }

    [Fact]
    public async Task RequestEmailChange_WhenEmailDeliveryFailed_ShouldReturn500InternalServerError()
    {
        var authCustomer = await _factory.RegisterAuthenticatedCustomerAsync();

        _factory.EmailServiceMock
            .Setup(service => service.SendEmailAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Failure(EmailDeliveryErrors.SendFailed()));

        try
        {
            var newEmail = TestDataGenerator.GenerateEmailAddress();
            var emailChangeResponse = await authCustomer.Client.PostRequestEmailChangeAsync(newEmail);
            Assert.Equal(HttpStatusCode.InternalServerError, emailChangeResponse.StatusCode);
        }
        finally
        {
            _factory.ResetEmailServiceMock();
        }
    }
}
