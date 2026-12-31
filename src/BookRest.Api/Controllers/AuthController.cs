using Asp.Versioning;
using BookRest.Api.Abstractions;
using BookRest.Api.Constants;
using BookRest.Application.Features.Account.Commands.ConfirmEmailChange;
using BookRest.Application.Features.Account.Common;
using BookRest.Application.Features.Authentication.Commands.ForgotPassword;
using BookRest.Application.Features.Authentication.Commands.Login;
using BookRest.Application.Features.Authentication.Commands.Reauthenticate;
using BookRest.Application.Features.Authentication.Commands.Refresh;
using BookRest.Application.Features.Authentication.Commands.RegisterCustomer;
using BookRest.Application.Features.Authentication.Commands.RegisterOwner;
using BookRest.Application.Features.Authentication.Commands.ResendEmailVerification;
using BookRest.Application.Features.Authentication.Commands.ResetPassword;
using BookRest.Application.Features.Authentication.Commands.Revoke;
using BookRest.Application.Features.Authentication.Commands.VerifyEmail;
using BookRest.Application.Features.Authentication.Common;
using BookRest.Domain.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BookRest.Api.Controllers;

[ApiVersion(1)]
[Route("api/v{v:apiVersion}/[controller]")]
public class AuthController : ApiController
{
    public AuthController(ISender sender) : base(sender)
    {
    }

    /// <summary>
    /// Authenticate user and return JWT tokens.
    /// </summary>
    [MapToApiVersion(1)]
    [HttpPost("login")]
    [ProducesResponseType(typeof(AuthenticationResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login([FromBody] LoginRequestDto request)
    {
        var command = new LoginCommand(request.Email, request.Password);
        var result = await Sender.Send(command);

        return ToHttpResult(result);
    }

    /// <summary>
    /// Register new customer and return JWT tokens.
    /// </summary>
    [MapToApiVersion(1)]
    [HttpPost("customers/register")]
    [ProducesResponseType(typeof(AuthenticationResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RegisterCustomer([FromBody] RegisterCustomerRequestDto request)
    {
        var command = new RegisterCustomerCommand(request.UserName, request.Email, request.Password, request.ConfirmPassword);
        var result = await Sender.Send(command);

        return ToHttpResult(result);
    }

    /// <summary>
    /// Register new owner and return JWT tokens.
    /// </summary>
    [MapToApiVersion(1)]
    [HttpPost("owners/register")]
    [ProducesResponseType(typeof(AuthenticationResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RegisterOwner([FromBody] RegisterOwnerRequestDto request)
    {
        var command = new RegisterOwnerCommand(request.UserName, request.Email, request.Password, request.ConfirmPassword);
        var result = await Sender.Send(command);

        return ToHttpResult(result);
    }

    /// <summary>
    /// Exchange a refresh token for a new pair of refresh token and access token.
    /// </summary>
    [MapToApiVersion(1)]
    [HttpPost("refresh")]
    [ProducesResponseType(typeof(AuthenticationResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Refresh([FromBody] RefreshTokenRequestDto request)
    {
        var command = new RefreshTokenCommand(request.RefreshToken);
        var result = await Sender.Send(command);

        return ToHttpResult(result);
    }

    /// <summary>
    /// Revoke a refresh tokenn.
    /// </summary>
    [MapToApiVersion(1)]
    [HttpPost("revoke")]
    [ProducesResponseType(typeof(Result), StatusCodes.Status200OK)]
    public async Task<IActionResult> Revoke([FromBody] RevokeTokenRequestDto request)
    {
        var command = new RevokeTokenCommand(request.RefreshToken, request.Reason);
        var result = await Sender.Send(command);

        return ToHttpResult(result, Ok);
    }

    /// <summary>
    /// Confirm an email address using the link sent by email.
    /// </summary>
    [MapToApiVersion(1)]
    [HttpGet("verify-email", Name = AuthRouteNames.VerifyEmail)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> VerifyEmail([FromQuery] Guid userId, [FromQuery] string confirmationToken)
    {
        var command = new VerifyEmailCommand(userId, confirmationToken);
        var result = await Sender.Send(command);

        return ToHttpResult(result, Ok);
    }

    /// <summary>
    /// Send a new verification email.
    /// </summary>
    [MapToApiVersion(1)]
    [HttpPost("verify-email/resend")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ResendEmailVerification([FromBody] ResendEmailVerificationRequestDto request)
    {
        var command = new ResendEmailVerificationCommand(request.Email);
        var result = await Sender.Send(command);

        return ToHttpResult(result, Ok);
    }

    /// <summary>
    /// Send a password reset link.
    /// </summary>
    [MapToApiVersion(1)]
    [HttpPost("forgot-password")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequestDto request)
    {
        var command = new ForgotPasswordCommand(request.Email);
        var result = await Sender.Send(command);

        return ToHttpResult(result, Ok);
    }

    /// <summary>
    /// Resets a password.
    /// </summary>
    [MapToApiVersion(1)]
    [HttpPost("reset-password")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequestDto request)
    {
        var command = new ResetPasswordCommand(
            request.UserId,
            request.ResetToken,
            request.NewPassword,
            request.ConfirmPassword);

        var result = await Sender.Send(command);

        return ToHttpResult(result, Ok);
    }

    /// <summary>
    ///  Confirm an email change using the data from the link sent to the new email.
    /// </summary>
    [MapToApiVersion(1)]
    [HttpPost("email/confirm-email-change")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> ConfirmEmailChange([FromBody] ConfirmEmailChangeDto request)
    {
        var command = new ConfirmEmailChangeCommand(request.UserId, request.NewEmail, request.ChangeToken);
        var result = await Sender.Send(command);

        return ToHttpResult(result, Ok);
    }

    /// <summary>
    ///  Reauthenticates the user using the provided password. Returns a short-lived access token (5 minutes)
    /// </summary>
    [MapToApiVersion(1)]
    [HttpPost("reauthenticate")]
    [Authorize]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> Reauthenticate([FromBody] ReauthenticateRequestDto request)
    {
        var command = new ReauthenticateCommand(request.CurrentPassword);
        var result = await Sender.Send(command);

        return ToHttpResult(result);
    }
}
