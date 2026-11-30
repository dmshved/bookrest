namespace BookRest.Application.Features.Account.Commands.RequestEmailChange;

public sealed record RequestEmailChangeCommand(
    string NewEmail, string CurrentPassword) : ICommand;
