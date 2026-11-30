using BookRest.Application.Common.Interfaces.Repositories;
using BookRest.Application.Features.Account.Notifications;

namespace BookRest.Application.Features.Customers.NotificationHandlers;

public class SyncCustomerEmailNotificationHandler : INotificationHandler<UserEmailChangedNotification>
{
    private readonly ICustomerRepository _customerRepository;

    public SyncCustomerEmailNotificationHandler(ICustomerRepository customerRepository)
    {
        _customerRepository = customerRepository;
    }

    public async Task Handle(UserEmailChangedNotification notification, CancellationToken cancellationToken)
    {
        var customer = await _customerRepository.GetByApplicationUserIdAsync(notification.ApplicationUserId, cancellationToken);

        customer?.ChangeEmail(notification.NewEmail);
    }
}
