using BookRest.Application.Common.Errors;
using BookRest.Application.Common.Interfaces;
using BookRest.Application.Common.Interfaces.Repositories;
using BookRest.Domain.Errors;
using BookRest.Domain.Shared;

namespace BookRest.Application.Features.Owners.Commands.UpdateOwnerProfile;

public class UpdateOwnerProfileCommandHandler : ICommandHandler<UpdateOwnerProfileCommand>
{
    private readonly ICurrentUserService _currentUserService;
    private readonly IOwnerRepository _ownerRepository;
    private readonly IIdentityService _identityService;
    private readonly IUnitOfWork _unitOfWork;

    public UpdateOwnerProfileCommandHandler(
        ICurrentUserService currentUserService,
        IOwnerRepository ownerRepository,
        IIdentityService identityService,
        IUnitOfWork unitOfWork)
    {
        _currentUserService = currentUserService;
        _ownerRepository = ownerRepository;
        _identityService = identityService;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(UpdateOwnerProfileCommand request, CancellationToken cancellationToken)
    {

        var applicationUserId = _currentUserService.ApplicationUserId;

        // Provide check for null even though Authorization middleware will fail in case user is not authenticated
        if (applicationUserId == null)
        {
            return Result.Failure(IdentityErrors.Unauthorized());
        }

        var owner = await _ownerRepository.GetByApplicationUserIdAsync(applicationUserId.Value, cancellationToken);

        if (owner == null)
        {
            return Result.Failure(OwnerErrors.NotFoundById(applicationUserId.Value));
        }

        // In case the name is the same - update nothing
        if (owner.UserName == request.UserName)
        {
            return Result.Success();
        }

        return await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            // Update identity user first
            var setNameResult = await _identityService.SetUserNameAsync(applicationUserId.Value, request.UserName);

            if (setNameResult.IsFailure)
            {
                return setNameResult;
            }

            // Update customer entity
            owner.UpdateProfile(userName: request.UserName);

            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return Result.Success();
        }, cancellationToken);
    }
}
