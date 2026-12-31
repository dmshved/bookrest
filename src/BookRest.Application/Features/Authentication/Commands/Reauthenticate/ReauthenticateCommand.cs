using BookRest.Application.Features.Authentication.Common;

namespace BookRest.Application.Features.Authentication.Commands.Reauthenticate;

public sealed record ReauthenticateCommand(string CurrentPassword) : ICommand<ReauthenticationResponseDto>;
