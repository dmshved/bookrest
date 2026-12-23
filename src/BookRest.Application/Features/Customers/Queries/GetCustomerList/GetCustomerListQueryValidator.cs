using BookRest.Application.Common.Pagination;

namespace BookRest.Application.Features.Customers.Queries.GetCustomerList;

public class GetCustomerListQueryValidator : AbstractValidator<GetCustomerListQuery>
{
    public GetCustomerListQueryValidator()
    {
        RuleFor(q => q.Search)
            .MaximumLength(PaginationLimits.MaxSearchLength);

        RuleFor(q => q.SortBy)
            .Must(value => value is null || string.Equals(value, "createdAt", StringComparison.OrdinalIgnoreCase))
            .WithMessage("Customers can only be sorted by 'createdAt'.");

        RuleFor(q => q.SortDirection)
            .Must(value => value is null
                           || string.Equals(value, "asc", StringComparison.OrdinalIgnoreCase)
                           || string.Equals(value, "desc", StringComparison.OrdinalIgnoreCase))
            .WithMessage("Sorting direction can only be 'asc' or 'desc'.");

        RuleFor(q => q.Cursor)
            .MaximumLength(200);
    }
}
