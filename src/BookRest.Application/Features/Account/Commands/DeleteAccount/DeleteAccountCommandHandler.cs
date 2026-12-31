using BookRest.Application.Common.Errors;
using BookRest.Application.Common.Interfaces;
using BookRest.Application.Common.Interfaces.Repositories;
using BookRest.Application.Features.Account.Notifications;
using BookRest.Domain.Shared;

namespace BookRest.Application.Features.Account.Commands.DeleteAccount;

public class DeleteAccountCommandHandler : ICommandHandler<DeleteAccountCommand>
{
    private readonly ICurrentUserService _currentUserService;
    private readonly IIdentityService _identityService;
    private readonly IRefreshTokenRepository _refreshTokenRepository;
    private readonly IPublisher _publisher;
    private readonly IUnitOfWork _unitOfWork;

    public DeleteAccountCommandHandler(
        ICurrentUserService currentUserService,
        IIdentityService identityService,
        IRefreshTokenRepository refreshTokenRepository,
        IPublisher publisher,
        IUnitOfWork unitOfWork)
    {
        _currentUserService = currentUserService;
        _identityService = identityService;
        _refreshTokenRepository = refreshTokenRepository;
        _publisher = publisher;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(DeleteAccountCommand request, CancellationToken cancellationToken)
    {
        // check the current user id - unauthenticated in case null
        var applicationUserId = _currentUserService.ApplicationUserId;

        if (applicationUserId == null)
        {
            return Result.Failure(IdentityErrors.Unauthorized());
        }

        return await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            // Revoke all refresh tokens for user
            await _refreshTokenRepository.RemoveAllTokensForUserAsync(applicationUserId.Value, cancellationToken);

            // Notify about account deletion
            await _publisher.Publish(new AccountDeletedNotification(applicationUserId.Value), cancellationToken);

            // Persist domain deletion before deleting the identity user
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            // Delete identity user
            return await _identityService.DeleteUserAsync(applicationUserId.Value);
        }, cancellationToken);
    }
}
