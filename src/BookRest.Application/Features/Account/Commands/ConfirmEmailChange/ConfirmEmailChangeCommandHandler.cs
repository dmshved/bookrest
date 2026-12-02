using BookRest.Application.Common.Interfaces;
using BookRest.Application.Features.Account.Notifications;
using BookRest.Domain.Shared;
using BookRest.Domain.ValueObjects;

namespace BookRest.Application.Features.Account.Commands.ConfirmEmailChange;

public sealed class ConfirmEmailChangeCommandHandler : ICommandHandler<ConfirmEmailChangeCommand>
{
    private readonly IIdentityService _identityService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IPublisher _publisher;

    public ConfirmEmailChangeCommandHandler(
        IIdentityService identityService,
        IUnitOfWork unitOfWork,
        IPublisher publisher)
    {
        _identityService = identityService;
        _unitOfWork = unitOfWork;
        _publisher = publisher;
    }

    public async Task<Result> Handle(ConfirmEmailChangeCommand request, CancellationToken cancellationToken)
    {
        var emailResult = Email.Create(request.NewEmail);

        if (emailResult.IsFailure)
        {
            return Result.Failure(emailResult.Error!.Value);
        }

        return await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            // Update identity user
            var emailChangeResult = await _identityService.ChangeEmailAsync(request.ApplicationUserId, request.NewEmail, request.ChangeToken);

            if (emailChangeResult.IsFailure)
            {
                return emailChangeResult;
            }

            // Publish the notification
            var notification = new UserEmailChangedNotification(request.ApplicationUserId, emailResult.Value);
            await _publisher.Publish(notification, cancellationToken);

            // Persist changes
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return Result.Success();
        }, cancellationToken);
    }
}
