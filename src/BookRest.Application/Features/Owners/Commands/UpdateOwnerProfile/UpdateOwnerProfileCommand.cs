namespace BookRest.Application.Features.Owners.Commands.UpdateOwnerProfile;

public sealed record UpdateOwnerProfileCommand(string UserName) : ICommand;
