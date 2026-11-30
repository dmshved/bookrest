namespace BookRest.Application.Features.Account.Commands.ConfirmEmailChange;

public class ConfirmEmailChangeCommandValidator : AbstractValidator<ConfirmEmailChangeCommand>
{
    public ConfirmEmailChangeCommandValidator()
    {
        RuleFor(c => c.ApplicationUserId)
            .NotEmpty()
            .NotEmpty().WithMessage("User Id is required.");

        RuleFor(c => c.NewEmail)
            .NotEmpty().WithMessage("New email is required.")
            .EmailAddress().WithMessage("Invalid email format.");

        RuleFor(c => c.ChangeToken)
            .NotEmpty()
            .NotEmpty().WithMessage("Change email token is required.");
    }
}
