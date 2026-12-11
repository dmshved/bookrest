using BookRest.Application.Common.Errors;
using BookRest.Application.Common.Interfaces;
using BookRest.Application.Features.Owners.Common;
using BookRest.Application.Features.Owners.Services;
using BookRest.Domain.Shared;

namespace BookRest.Application.Features.Owners.Queries.GetMyOwnerProfile;

public class GetMyOwnerProfileQueryHandler : IQueryHandler<GetMyOwnerProfileQuery, OwnerProfileResponseDto>
{
    private readonly ICurrentUserService _currentUserService;
    private readonly OwnerProfileReader _profileReader;

    public GetMyOwnerProfileQueryHandler(
        ICurrentUserService currentUserService,
        OwnerProfileReader profileReader)
    {
        _currentUserService = currentUserService;
        _profileReader = profileReader;
    }

    public async Task<Result<OwnerProfileResponseDto>> Handle(GetMyOwnerProfileQuery request, CancellationToken cancellationToken)
    {
        var applicationUserId = _currentUserService.ApplicationUserId;

        // Provide check for null even though Authorization middleware will fail in case user is not authenticated
        if (applicationUserId == null)
        {
            return Result<OwnerProfileResponseDto>.Failure(IdentityErrors.Unauthorized());
        }

        return await _profileReader.ReadAsync(applicationUserId.Value, cancellationToken);
    }
}
