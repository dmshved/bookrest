using System.Net;
using System.Text.RegularExpressions;
using System.Web;
using BookRest.Api.IntegrationTests.Common.Models.Emailing;
using BookRest.Application.Common.Interfaces;
using Microsoft.Extensions.DependencyInjection;

namespace BookRest.Api.IntegrationTests.Infrastructure;

internal static class EmailTestExtensions
{
    private const string RegexLinkPattern = "href='(?<url>[^']+)'";

    /// <summary>
    /// Returns the recorded emails down to the ones addressed to the given address. Comparison is case-insensitive.
    /// </summary>
    public static IEnumerable<SentEmail> EmailsSentTo(this BookRestWebApplicationFactory factory, string address)
    {
        return factory.SentEmails.Where(e => e.ToAddress.Equals(address, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Returns the recorded emails with password reset link.
    /// </summary>
    public static IEnumerable<SentEmail> PasswordResetEmailsSentTo(this BookRestWebApplicationFactory factory, string address)
    {
        return factory.EmailsSentTo(address)
            .Where(e => e.Subject == "Reset your password");
    }

    /// <summary>
    /// Returns the recorded emails with email change link.
    /// </summary>
    public static IEnumerable<SentEmail> EmailChangeEmailsSentTo(this BookRestWebApplicationFactory factory, string address)
    {
        return factory.EmailsSentTo(address)
            .Where(e => e.Subject == "Confirm your new email address");
    }

    /// <summary>
    /// Returns the email verification link from the sent email.
    /// </summary>
    /// <param name="email">Sent email.</param>
    /// <returns>An <see cref="EmailVerificationLink"/> containing the email verification link data.</returns>
    /// <exception cref="InvalidOperationException">Thrown if the regex <see cref="RegexLinkPattern"/> match failed.</exception>
    public static EmailVerificationLink GetEmailVerificationLink(this SentEmail email)
    {
        var match = Regex.Match(email.Body, RegexLinkPattern);

        if (!match.Success)
        {
            throw new InvalidOperationException($"Failed to get link from the email body: {email.Body}");
        }

        // The host part in the uri comes from appsettings.json ApiOptions:PublicBaseUrl, so we need only path and query part
        var uri = new Uri(WebUtility.HtmlDecode(match.Groups["url"].Value));
        // Decodes the values from the query string
        var query = HttpUtility.ParseQueryString(uri.Query);

        var applicationUserId = Guid.Parse(query["applicationUserId"]!);
        var confirmationToken = query["confirmationToken"]!;

        return new EmailVerificationLink(
            PathAndQuery: uri.PathAndQuery,
            ApplicationUserId: applicationUserId,
            ConfirmationToken: confirmationToken);
    }

    /// <summary>
    /// Returns the password reset link from the sent email.
    /// </summary>
    /// <param name="email">Sent email.</param>
    /// <returns>A <see cref="PasswordResetLink"/> containing the password reset link data.</returns>
    /// <exception cref="InvalidOperationException">Thrown if the regex <see cref="RegexLinkPattern"/> match failed.</exception>
    public static PasswordResetLink GetPasswordResetLink(this SentEmail email)
    {
        var match = Regex.Match(email.Body, RegexLinkPattern);

        if (!match.Success)
        {
            throw new InvalidOperationException($"Failed to get link from the email body: {email.Body}");
        }

        var uri = new Uri(WebUtility.HtmlDecode(match.Groups["url"].Value));
        // Decodes the values from the query string
        var query = HttpUtility.ParseQueryString(uri.Query);

        var pageUrl = uri.GetLeftPart(UriPartial.Path);
        var applicationUserId = Guid.Parse(query["applicationUserId"]!);
        var resetToken = query["resetToken"]!;

        return new PasswordResetLink(
            pageUrl,
            applicationUserId,
            resetToken);
    }

    /// <summary>
    /// Returns the email change link from the sent email.
    /// </summary>
    /// <param name="email">Sent email.</param>
    /// <returns>A <see cref="EmailChangeLink"/> containing the email change link data.</returns>
    /// <exception cref="InvalidOperationException">Thrown if the regex <see cref="RegexLinkPattern"/> match failed.</exception>
    public static EmailChangeLink GetEmailChangeLink(this SentEmail email)
    {
        var match = Regex.Match(email.Body, RegexLinkPattern);

        if (!match.Success)
        {
            throw new InvalidOperationException($"Failed to get link from the email body: {email.Body}");
        }

        var uri = new Uri(WebUtility.HtmlDecode(match.Groups["url"].Value));
        // Decodes the values from the query string
        var query = HttpUtility.ParseQueryString(uri.Query);

        var pageUrl = uri.GetLeftPart(UriPartial.Path);
        var applicationUserId = Guid.Parse(query["applicationUserId"]!);
        var newEmail = query["newEmail"]!;
        var changeToken = query["changeToken"]!;

        return new EmailChangeLink(
            pageUrl,
            applicationUserId,
            newEmail,
            changeToken);
    }

    public static async Task<bool> IsEmailConfirmedAsync(this BookRestWebApplicationFactory factory, string email)
    {
        using var scope = factory.Services.CreateScope();
        var identityService = scope.ServiceProvider.GetRequiredService<IIdentityService>();

        var userInfo = await identityService.GetByEmailAsync(email);

        return userInfo != null && await identityService.IsEmailConfirmedAsync(userInfo.ApplicationUserId);
    }
}
