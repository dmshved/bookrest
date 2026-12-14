using System.Net;
using BookRest.Application.Common.Interfaces;
using BookRest.Application.Common.Interfaces.Emailing;
using BookRest.Domain.Shared;

namespace BookRest.Application.Features.Account.Services;

public sealed class EmailChangeService : IEmailChangeService
{
    private readonly IIdentityService _identityService;
    private readonly IEmailChangeLinkFactory _linkFactory;
    private readonly IEmailService _emailService;

    public EmailChangeService(
        IIdentityService identityService,
        IEmailChangeLinkFactory linkFactory,
        IEmailService emailService)
    {
        _identityService = identityService;
        _linkFactory = linkFactory;
        _emailService = emailService;
    }

    public async Task<Result> SendAsync(Guid applicationUserId, string email, CancellationToken cancellationToken = default)
    {
        var tokenResult = await _identityService.GenerateChangeEmailTokenAsync(applicationUserId, email);

        if (tokenResult.IsFailure)
        {
            return Result.Failure(tokenResult.Error!.Value);
        }

        var confirmationLink = _linkFactory.Create(applicationUserId, email, tokenResult.Value);
        var encodedConfirmationLink = WebUtility.HtmlEncode(confirmationLink);

        return await _emailService.SendEmailAsync(
            toAddress: email,
            subject: "Confirm your new email address",
            body: $"<p>To confirm your new email address, open this link:</p>" +
                  $"<p><a href='{encodedConfirmationLink}'>{encodedConfirmationLink}</a></p>" +
                  $"<p>If you didn't request this, ignore this email.</p>",
            cancellationToken: cancellationToken);
    }
}
