using BookRest.Application.Common.Interfaces;
using BookRest.Application.Common.Interfaces.Repositories;
using BookRest.Application.Features.Customers.Common;
using BookRest.Domain.Errors;
using BookRest.Domain.Shared;

namespace BookRest.Application.Features.Customers.Services;

public sealed class CustomerProfileReader
{
    private readonly IIdentityService _identityService;
    private readonly ICustomerRepository _customerRepository;

    public CustomerProfileReader(
        IIdentityService identityService,
        ICustomerRepository customerRepository)
    {
        _identityService = identityService;
        _customerRepository = customerRepository;
    }

    public async Task<Result<CustomerProfileResponseDto>> ReadAsync(Guid applicationUserId, CancellationToken cancellationToken)
    {
        var customer = await _customerRepository.GetByApplicationUserIdAsync(applicationUserId, cancellationToken);

        if (customer == null)
        {
            return Result<CustomerProfileResponseDto>.Failure(CustomerErrors.NotFoundById(applicationUserId));
        }

        // Retrieve the email address from the identity in order to return to the user the exact address they provided
        var email = await _identityService.GetUserEmailAsync(applicationUserId);

        if (email == null)
        {
            return Result<CustomerProfileResponseDto>.Failure(CustomerErrors.MissingEmail(applicationUserId));
        }

        var profileDto = new CustomerProfileResponseDto(
            UserId: customer.ApplicationUserId,
            UserName: customer.UserName,
            Email: email);

        return Result<CustomerProfileResponseDto>.Success(profileDto);
    }
}
