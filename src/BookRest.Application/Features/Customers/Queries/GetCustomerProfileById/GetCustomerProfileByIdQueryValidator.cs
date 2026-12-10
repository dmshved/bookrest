namespace BookRest.Application.Features.Customers.Queries.GetCustomerProfileById;

public class GetCustomerProfileByIdQueryValidator : AbstractValidator<GetCustomerProfileByIdQuery>
{
    public GetCustomerProfileByIdQueryValidator()
    {
        RuleFor(c => c.ApplicationUserId)
            .NotEmpty().WithMessage("User id cannot be empty.");
    }
}
