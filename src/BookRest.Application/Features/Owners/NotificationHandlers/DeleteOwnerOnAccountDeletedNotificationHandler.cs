using BookRest.Application.Common.Interfaces.Repositories;
using BookRest.Application.Features.Account.Notifications;

namespace BookRest.Application.Features.Owners.NotificationHandlers;

public class DeleteOwnerOnAccountDeletedNotificationHandler : INotificationHandler<AccountDeletedNotification>
{
    private readonly IOwnerRepository _ownerRepository;

    public DeleteOwnerOnAccountDeletedNotificationHandler(IOwnerRepository ownerRepository)
    {
        _ownerRepository = ownerRepository;
    }

    public async Task Handle(AccountDeletedNotification notification, CancellationToken cancellationToken)
    {
        var owner = await _ownerRepository.GetByApplicationUserIdAsync(notification.ApplicationUserId, cancellationToken);

        if (owner != null)
        {
            _ownerRepository.Remove(owner);
        }
    }
}
