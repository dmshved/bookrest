using Asp.Versioning;
using BookRest.Api.Abstractions;
using BookRest.Application.Common.Pagination;
using BookRest.Application.Features.Owners.Commands.UpdateOwnerProfile;
using BookRest.Application.Features.Owners.Common;
using BookRest.Application.Features.Owners.Queries.GetMyOwnerProfile;
using BookRest.Application.Features.Owners.Queries.GetOwnerList;
using BookRest.Application.Features.Owners.Queries.GetOwnerProfileById;
using BookRest.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BookRest.Api.Controllers;

[ApiVersion(1)]
[Route("api/v{v:apiVersion}/[controller]")]
[Authorize]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
public class OwnersController : ApiController
{
    public OwnersController(ISender sender) : base(sender)
    {
    }

    /// <summary>
    /// Get the list of owners.
    /// </summary>
    [MapToApiVersion(1)]
    [HttpGet]
    [Authorize(Policy = Permissions.Owners.View)]
    [ProducesResponseType(typeof(CursorPage<OwnerListItemResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetList([FromQuery] GetOwnerListRequestDto request)
    {
        var query = new GetOwnerListQuery(
            request.Search,
            request.PageSize,
            request.SortBy,
            request.SortDirection,
            request.Cursor);

        var result = await Sender.Send(query);

        return ToHttpResult(result);
    }

    /// <summary>
    /// Get the current owner profile.
    /// </summary>
    [MapToApiVersion(1)]
    [HttpGet("me")]
    [Authorize(Policy = Permissions.Owners.ViewSelf)]
    [ProducesResponseType(typeof(OwnerProfileResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetMyProfile()
    {
        var command = new GetMyOwnerProfileQuery();
        var result = await Sender.Send(command);

        return ToHttpResult(result);
    }

    /// <summary>
    /// Get the owner profile by id.
    /// </summary>
    [MapToApiVersion(1)]
    [HttpGet("{userId:guid}")]
    [Authorize(Policy = Permissions.Owners.View)]
    [ProducesResponseType(typeof(OwnerProfileResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetProfileById(Guid userId)
    {
        var command = new GetOwnerProfileByIdQuery(userId);
        var result = await Sender.Send(command);

        return ToHttpResult(result);
    }

    /// <summary>
    /// Updates the owner profile.
    /// </summary>
    [MapToApiVersion(1)]
    [HttpPut("me")]
    [Authorize(Policy = Permissions.Owners.Edit)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateProfile([FromBody] UpdateOwnerProfileRequestDto request)
    {
        var command = new UpdateOwnerProfileCommand(request.UserName);
        var result = await Sender.Send(command);

        return ToHttpResult(result, Ok);
    }
}
