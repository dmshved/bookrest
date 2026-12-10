using BookRest.Application.Common.Errors;
using BookRest.Application.Common.Interfaces;
using BookRest.Application.Features.Customers.Common;
using BookRest.Application.Features.Customers.Services;
using BookRest.Domain.Shared;

namespace BookRest.Application.Features.Customers.Queries.GetMyCustomerProfile;

public class GetMyCustomerProfileQueryHandler : IQueryHandler<GetMyCustomerProfileQuery, CustomerProfileResponseDto>
{
    private readonly ICurrentUserService _currentUserService;
    private readonly CustomerProfileReader _profileReader;

    public GetMyCustomerProfileQueryHandler(
        ICurrentUserService currentUserService,
        CustomerProfileReader profileReader)
    {
        _currentUserService = currentUserService;
        _profileReader = profileReader;
    }

    public async Task<Result<CustomerProfileResponseDto>> Handle(GetMyCustomerProfileQuery request, CancellationToken cancellationToken)
    {
        var applicationUserId = _currentUserService.ApplicationUserId;

        // Provide check for null even though Authorization middleware will fail in case user is not authenticated
        if (applicationUserId == null)
        {
            return Result<CustomerProfileResponseDto>.Failure(IdentityErrors.Unauthorized());
        }

        return await _profileReader.ReadAsync(applicationUserId.Value, cancellationToken);
    }
}
