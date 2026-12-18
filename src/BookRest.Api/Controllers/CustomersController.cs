using Asp.Versioning;
using BookRest.Api.Abstractions;
using BookRest.Application.Common.Pagination;
using BookRest.Application.Features.Customers.Commands.UpdateCustomerProfile;
using BookRest.Application.Features.Customers.Common;
using BookRest.Application.Features.Customers.Queries.GetCustomerList;
using BookRest.Application.Features.Customers.Queries.GetCustomerProfileById;
using BookRest.Application.Features.Customers.Queries.GetMyCustomerProfile;
using BookRest.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BookRest.Api.Controllers;

[ApiVersion(1)]
[Route("api/v{v:apiVersion}/[controller]")]
[Authorize]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
public class CustomersController : ApiController
{
    public CustomersController(ISender sender) : base(sender)
    {
    }

    /// <summary>
    /// Get the list of customers.
    /// </summary>
    [MapToApiVersion(1)]
    [HttpGet]
    [Authorize(Policy = Permissions.Customers.View)]
    [ProducesResponseType(typeof(CursorPage<CustomerListItemResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetList([FromQuery] GetCustomerListRequestDto request)
    {
        var query = new GetCustomerListQuery(
            request.Search,
            request.PageSize,
            request.SortBy,
            request.SortDirection,
            request.Cursor);

        var result = await Sender.Send(query);

        return ToHttpResult(result);
    }

    /// <summary>
    /// Get the current customer profile.
    /// </summary>
    [MapToApiVersion(1)]
    [HttpGet("me")]
    [Authorize(Policy = Permissions.Customers.ViewSelf)]
    [ProducesResponseType(typeof(CustomerProfileResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetMyProfile()
    {
        var command = new GetMyCustomerProfileQuery();
        var result = await Sender.Send(command);

        return ToHttpResult(result);
    }

    /// <summary>
    /// Get the customer profile by id.
    /// </summary>
    [MapToApiVersion(1)]
    [HttpGet("{userId:guid}")]
    [Authorize(Policy = Permissions.Customers.View)]
    [ProducesResponseType(typeof(CustomerProfileResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetProfileById(Guid userId)
    {
        var command = new GetCustomerProfileByIdQuery(userId);
        var result = await Sender.Send(command);

        return ToHttpResult(result);
    }

    /// <summary>
    /// Updates the user profile.
    /// </summary>
    [MapToApiVersion(1)]
    [HttpPut("me")]
    [Authorize(Policy = Permissions.Customers.Edit)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateProfile([FromBody] UpdateCustomerProfileRequestDto request)
    {
        var command = new UpdateCustomerProfileCommand(request.UserName);
        var result = await Sender.Send(command);

        return ToHttpResult(result, Ok);
    }
}
