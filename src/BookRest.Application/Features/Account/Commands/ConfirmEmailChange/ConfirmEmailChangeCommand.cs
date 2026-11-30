namespace BookRest.Application.Features.Account.Commands.ConfirmEmailChange;

public sealed record ConfirmEmailChangeCommand(
    Guid ApplicationUserId,
    string NewEmail,
    string ChangeToken) : ICommand;
