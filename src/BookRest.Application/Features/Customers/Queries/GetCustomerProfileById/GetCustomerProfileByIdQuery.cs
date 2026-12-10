using BookRest.Application.Features.Customers.Common;

namespace BookRest.Application.Features.Customers.Queries.GetCustomerProfileById;

public sealed record GetCustomerProfileByIdQuery(Guid ApplicationUserId) : IQuery<CustomerProfileResponseDto>;
