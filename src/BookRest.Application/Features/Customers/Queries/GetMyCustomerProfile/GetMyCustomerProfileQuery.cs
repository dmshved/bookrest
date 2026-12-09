using BookRest.Application.Features.Customers.Common;

namespace BookRest.Application.Features.Customers.Queries.GetMyCustomerProfile;

public sealed record GetMyCustomerProfileQuery() : IQuery<CustomerProfileResponseDto>;
