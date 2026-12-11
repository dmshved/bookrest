namespace BookRest.Application.Features.Owners.Queries.GetOwnerProfileById;

public class GetOwnerProfileByIdQueryValidator : AbstractValidator<GetOwnerProfileByIdQuery>
{
    public GetOwnerProfileByIdQueryValidator()
    {
        RuleFor(q => q.ApplicationUserId)
            .NotEmpty().WithMessage("User id cannot be empty.");
    }
}
