using BookRest.Application.Common.Errors;
using BookRest.Application.Common.Interfaces;
using BookRest.Application.Features.Authentication.Common;
using BookRest.Domain.Constants;
using BookRest.Domain.Shared;

namespace BookRest.Application.Features.Authentication.Commands.Reauthenticate;

public class ReauthenticateCommandHandler : ICommandHandler<ReauthenticateCommand, ReauthenticationResponseDto>
{
    private readonly IIdentityService _identityService;
    private readonly ICurrentUserService _currentUserService;
    private readonly ITokenProvider _tokenProvider;

    public ReauthenticateCommandHandler(
        IIdentityService identityService,
        ICurrentUserService currentUserService,
        ITokenProvider tokenProvider)
    {
        _identityService = identityService;
        _currentUserService = currentUserService;
        _tokenProvider = tokenProvider;
    }

    public async Task<Result<ReauthenticationResponseDto>> Handle(ReauthenticateCommand request, CancellationToken cancellationToken)
    {
        var applicationUserId = _currentUserService.ApplicationUserId;

        if (applicationUserId == null)
        {
            return Result<ReauthenticationResponseDto>.Failure(IdentityErrors.Unauthorized());
        }

        if (!await _identityService.CheckPasswordAsync(applicationUserId.Value, request.CurrentPassword))
        {
            return Result<ReauthenticationResponseDto>.Failure(IdentityErrors.InvalidCurrentPassword());
        }

        // Generate scoped access token, no refresh token needed
        var (accessTokenValue, accessTokenExpiresAt) = _tokenProvider.GenerateScopedAccessToken(applicationUserId.Value, Policies.AccountDelete);

        var reauthenticationResponseDto = new ReauthenticationResponseDto(
            accessTokenValue,
            accessTokenExpiresAt.ToString());

        return Result<ReauthenticationResponseDto>.Success(reauthenticationResponseDto);
    }
}
