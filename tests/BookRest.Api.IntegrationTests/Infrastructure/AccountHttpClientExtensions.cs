using System.Net.Http.Json;

namespace BookRest.Api.IntegrationTests.Infrastructure;

internal static class AccountHttpClientExtensions
{
    /// <summary>
    /// Requests the email change.
    /// Returns raw <see cref="HttpResponseMessage"/> for tests that assert on failures.
    /// </summary>
    /// <param name="httpClient">Default implementation of <see cref="HttpClient"/>.</param>
    /// <param name="newEmail">New email address.</param>
    /// <param name="currentPassword">Current user password.</param>
    /// <returns> A <see cref="HttpResponseMessage"/> containing HTTP response message including the status code and data.</returns>
    public static Task<HttpResponseMessage> PostRequestEmailChangeAsync(
        this HttpClient httpClient,
        string newEmail,
        string currentPassword = AuthenticationHttpClientExtensions.DefaultPassword)
    {
        return httpClient.PostAsJsonAsync("/api/v1/account/email/request-change", new { newEmail, currentPassword });
    }

    /// <summary>
    /// Deletes the account.
    /// Returns raw <see cref="HttpResponseMessage"/> for tests that assert on failures.
    /// </summary>
    /// <param name="httpClient">Default implementation of <see cref="HttpClient"/>.</param>
    /// <returns> A <see cref="HttpResponseMessage"/> containing HTTP response message including the status code and data.</returns>
    public static Task<HttpResponseMessage> DeleteAccountAsync(this HttpClient httpClient)
    {
        return httpClient.DeleteAsync("/api/v1/account/me");
    }
}
