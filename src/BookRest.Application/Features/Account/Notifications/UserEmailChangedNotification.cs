using BookRest.Domain.ValueObjects;

namespace BookRest.Application.Features.Account.Notifications;

public record UserEmailChangedNotification(
    Guid ApplicationUserId,
    Email NewEmail) : INotification;
