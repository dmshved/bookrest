using BookRest.Application.Features.Customers.Common;
using BookRest.Application.Features.Customers.Services;
using BookRest.Domain.Shared;

namespace BookRest.Application.Features.Customers.Queries.GetCustomerProfileById;

public class GetCustomerProfileByIdQueryHandler : IQueryHandler<GetCustomerProfileByIdQuery, CustomerProfileResponseDto>
{
    private readonly CustomerProfileReader _customerProfileReader;

    public GetCustomerProfileByIdQueryHandler(CustomerProfileReader customerProfileReader)
    {
        _customerProfileReader = customerProfileReader;
    }

    public Task<Result<CustomerProfileResponseDto>> Handle(GetCustomerProfileByIdQuery request, CancellationToken cancellationToken)
    {
        return _customerProfileReader.ReadAsync(request.ApplicationUserId, cancellationToken);
    }
}
