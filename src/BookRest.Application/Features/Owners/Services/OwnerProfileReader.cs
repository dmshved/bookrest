using BookRest.Application.Common.Interfaces;
using BookRest.Application.Common.Interfaces.Repositories;
using BookRest.Application.Features.Owners.Common;
using BookRest.Domain.Errors;
using BookRest.Domain.Shared;

namespace BookRest.Application.Features.Owners.Services;

public sealed class OwnerProfileReader
{
    private readonly IIdentityService _identityService;
    private readonly IOwnerRepository _ownerRepository;

    public OwnerProfileReader(
        IIdentityService identityService,
        IOwnerRepository ownerRepository)
    {
        _identityService = identityService;
        _ownerRepository = ownerRepository;
    }

    public async Task<Result<OwnerProfileResponseDto>> ReadAsync(Guid applicationUserId, CancellationToken cancellationToken)
    {
        var owner = await _ownerRepository.GetByApplicationUserIdAsync(applicationUserId, cancellationToken);

        if (owner == null)
        {
            return Result<OwnerProfileResponseDto>.Failure(OwnerErrors.NotFoundById(applicationUserId));
        }

        var email = await _identityService.GetUserEmailAsync(applicationUserId);

        if (email == null)
        {
            return Result<OwnerProfileResponseDto>.Failure(OwnerErrors.MissingEmail(applicationUserId));
        }

        var dto = new OwnerProfileResponseDto(
            UserId: applicationUserId,
            UserName: owner.UserName,
            Email: email);

        return Result<OwnerProfileResponseDto>.Success(dto);
    }
}
