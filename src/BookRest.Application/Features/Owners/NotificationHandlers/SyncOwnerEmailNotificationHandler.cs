using BookRest.Application.Common.Interfaces.Repositories;
using BookRest.Application.Features.Account.Notifications;

namespace BookRest.Application.Features.Owners.NotificationHandlers;

public class SyncOwnerEmailNotificationHandler : INotificationHandler<UserEmailChangedNotification>
{
    private readonly IOwnerRepository _ownerRepository;

    public SyncOwnerEmailNotificationHandler(IOwnerRepository ownerRepository)
    {
        _ownerRepository = ownerRepository;
    }

    public async Task Handle(UserEmailChangedNotification notification, CancellationToken cancellationToken)
    {
        var owner = await _ownerRepository.GetByApplicationUserIdAsync(notification.ApplicationUserId, cancellationToken);

        owner?.ChangeEmail(notification.NewEmail);
    }
}
