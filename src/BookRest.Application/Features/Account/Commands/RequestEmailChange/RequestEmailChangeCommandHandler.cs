using BookRest.Application.Common.Errors;
using BookRest.Application.Common.Interfaces;
using BookRest.Application.Common.Interfaces.Emailing;
using BookRest.Domain.Shared;
using BookRest.Domain.ValueObjects;

namespace BookRest.Application.Features.Account.Commands.RequestEmailChange;

public sealed class RequestEmailChangeCommandHandler : ICommandHandler<RequestEmailChangeCommand>
{
    private readonly IIdentityService _identityService;
    private readonly ICurrentUserService _currentUserService;
    private readonly IEmailChangeService _emailChangeService;

    public RequestEmailChangeCommandHandler(
        IIdentityService identityService,
        ICurrentUserService currentUserService,
        IEmailChangeService emailChangeService)
    {
        _identityService = identityService;
        _currentUserService = currentUserService;
        _emailChangeService = emailChangeService;
    }

    public async Task<Result> Handle(RequestEmailChangeCommand request, CancellationToken cancellationToken)
    {
        var applicationUserId = _currentUserService.ApplicationUserId;

        if (applicationUserId == null)
        {
            return Result.Failure(IdentityErrors.Unauthorized());
        }

        var emailResult = Email.Create(request.NewEmail);

        if (emailResult.IsFailure)
        {
            return Result.Failure(emailResult.Error!.Value);
        }

        if (!await _identityService.CheckPasswordAsync(applicationUserId.Value, request.CurrentPassword))
        {
            return ValidationResult.WithErrors([IdentityErrors.InvalidCurrentPassword()]);
        }

        var currentEmail = await _identityService.GetUserEmailAsync(applicationUserId.Value);

        if (string.Equals(currentEmail, request.NewEmail, StringComparison.OrdinalIgnoreCase))
        {
            return ValidationResult.WithErrors([IdentityErrors.NewEmailSameAsCurrent()]);
        }

        if (await _identityService.GetByEmailAsync(request.NewEmail) != null)
        {
            return Result.Failure(IdentityErrors.EmailAlreadyTaken());
        }

        // Send the email change link
        return await _emailChangeService.SendAsync(applicationUserId.Value, request.NewEmail, cancellationToken);
    }
}
