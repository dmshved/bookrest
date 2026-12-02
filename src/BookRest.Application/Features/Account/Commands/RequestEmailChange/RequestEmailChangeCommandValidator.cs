namespace BookRest.Application.Features.Account.Commands.RequestEmailChange;

public sealed class RequestEmailChangeCommandValidator : AbstractValidator<RequestEmailChangeCommand>
{
    public RequestEmailChangeCommandValidator()
    {
        RuleFor(c => c.NewEmail)
            .NotEmpty().WithMessage("New email is required.")
            .EmailAddress().WithMessage("Invalid email format.");

        RuleFor(c => c.CurrentPassword)
            .NotEmpty().WithMessage("Password is required.");
    }
}
