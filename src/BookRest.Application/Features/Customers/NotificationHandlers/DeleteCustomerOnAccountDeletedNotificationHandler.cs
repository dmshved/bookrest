using BookRest.Application.Common.Interfaces.Repositories;
using BookRest.Application.Features.Account.Notifications;

namespace BookRest.Application.Features.Customers.NotificationHandlers;

public class DeleteCustomerOnAccountDeletedNotificationHandler : INotificationHandler<AccountDeletedNotification>
{
    private readonly ICustomerRepository _customerRepository;

    public DeleteCustomerOnAccountDeletedNotificationHandler(ICustomerRepository customerRepository)
    {
        _customerRepository = customerRepository;
    }

    public async Task Handle(AccountDeletedNotification notification, CancellationToken cancellationToken)
    {
        var customer = await _customerRepository.GetByApplicationUserIdAsync(notification.ApplicationUserId, cancellationToken);

        if (customer != null)
        {
            _customerRepository.Remove(customer);
        }
    }
}
