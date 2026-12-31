using Asp.Versioning;
using BookRest.Api.Abstractions;
using BookRest.Application.Features.Account.Commands.DeleteAccount;
using BookRest.Application.Features.Account.Commands.RequestEmailChange;
using BookRest.Application.Features.Account.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BookRest.Api.Controllers;

[ApiVersion(1)]
[Route("api/v{v:apiVersion}/[controller]")]
[Authorize]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
public class AccountController : ApiController
{
    public AccountController(ISender sender) : base(sender)
    {
    }

    /// <summary>
    /// Send a confirmation link to a new email address.
    /// </summary>
    [MapToApiVersion(1)]
    [HttpPost("email/request-change")]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RequestEmailChange([FromBody] RequestEmailChangeDto request)
    {
        var command = new RequestEmailChangeCommand(request.NewEmail, request.CurrentPassword);
        var result = await Sender.Send(command);

        return ToHttpResult(result, Ok);
    }

    /// <summary>
    /// Delete account.
    /// </summary>
    [MapToApiVersion(1)]
    [HttpDelete("me")]
    [Authorize(Policy = "RequireAccountDeleteScope")]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteAccount()
    {
        var command = new DeleteAccountCommand();
        var result = await Sender.Send(command);

        return ToHttpResult(result, NoContent);
    }
}
