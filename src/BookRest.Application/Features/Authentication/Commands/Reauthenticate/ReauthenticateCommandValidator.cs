namespace BookRest.Application.Features.Authentication.Commands.Reauthenticate;

public class ReauthenticateCommandValidator : AbstractValidator<ReauthenticateCommand>
{
    public ReauthenticateCommandValidator()
    {
        RuleFor(c => c.CurrentPassword)
            .NotEmpty().WithMessage("Password is required.");
    }
}
