using BookRest.Api.Options;
using BookRest.Application.Common.Interfaces.Emailing;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;

namespace BookRest.Api.Services;

internal sealed class EmailChangeLinkFactory : IEmailChangeLinkFactory
{
    private readonly ClientOptions _clientOptions;

    public EmailChangeLinkFactory(IOptions<ClientOptions> apiOptions)
    {
        _clientOptions = apiOptions.Value;
    }

    public string Create(Guid applicationUserId, string newEmail, string confirmationToken)
    {
        var baseUrl = _clientOptions.ConfirmEmailChangeUrl;

        var uri = QueryHelpers.AddQueryString(baseUrl, new Dictionary<string, string?>
        {
            ["applicationUserId"] = applicationUserId.ToString(),
            ["newEmail"] = newEmail,
            ["confirmationToken"] = confirmationToken
        });

        return uri;
    }
}
