namespace BookRest.Application.Features.Account.Notifications;

public sealed record AccountDeletedNotification(Guid ApplicationUserId) : INotification;
