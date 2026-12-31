using System.Net.Http.Json;
using BookRest.Api.IntegrationTests.Infrastructure.Helpers;
using BookRest.Application.Features.Authentication.Common;

namespace BookRest.Api.IntegrationTests.Infrastructure;

internal static class AuthenticationHttpClientExtensions
{
    public const string DefaultPassword = "Password1!";
    public const string DefaultNewPassword = "NewPassword1!";

    /// <summary>
    /// Registers customer and returns an email.
    /// </summary>
    /// <param name="httpClient">Default implementation of <see cref="HttpClient"/>.</param>
    /// <param name="password">User password.</param>
    /// <returns> A <see cref="string"/> containing email of registered customer.</returns>
    public static async Task<string> RegisterCustomerAsync(this HttpClient httpClient, string password = DefaultPassword)
    {
        // Keep username unique
        var userName = $"tester-{Guid.NewGuid()}";
        // Keep email unique
        var email = TestDataGenerator.GenerateEmailAddress();

        var response = await httpClient.PostAsJsonAsync("/api/v1/auth/customers/register",
            new { userName, email, password, confirmPassword = password });

        response.EnsureSuccessStatusCode();

        return email;
    }

    /// <summary>
    /// Registers customer and returns jwt refresh and access tokens.
    /// Returns raw <see cref="HttpResponseMessage"/> for tests that assert on failures.
    /// </summary>
    /// <param name="httpClient">Default implementation of <see cref="HttpClient"/>.</param>
    /// <param name="userName">User name.</param>
    /// <param name="email">User email. Generates a unique email if not specified.</param>
    /// <param name="password">User password.</param>
    /// <param name="confirmPassword">Password confirmation.</param>
    /// <returns> A <see cref="HttpResponseMessage"/> containing HTTP response message including the status code and data.</returns>
    public static async Task<HttpResponseMessage> PostRegisterCustomerAsync(
        this HttpClient httpClient,
        string? userName = null,
        string? email = null,
        string password = DefaultPassword,
        string? confirmPassword = null)
    {
        email ??= TestDataGenerator.GenerateEmailAddress();
        userName ??= $"tester-{Guid.NewGuid()}";

        var response = await httpClient.PostAsJsonAsync("/api/v1/auth/customers/register",
            new { userName, email, password, confirmPassword = confirmPassword ?? password });

        return response;
    }

    /// <summary>
    /// Registers owner and returns an email.
    /// </summary>
    /// <param name="httpClient">Default implementation of <see cref="HttpClient"/>.</param>
    /// <param name="password">User password.</param>
    /// <returns> A <see cref="string"/> containing email of registered owner.</returns>
    public static async Task<string> RegisterOwnerAsync(this HttpClient httpClient, string password = DefaultPassword)
    {
        // Keep username unique
        var userName = $"tester-{Guid.NewGuid()}";
        // Keep email unique
        var email = TestDataGenerator.GenerateEmailAddress();

        var response = await httpClient.PostAsJsonAsync("/api/v1/auth/owners/register",
            new { userName, email, password, confirmPassword = password });

        response.EnsureSuccessStatusCode();

        return email;
    }

    /// <summary>
    /// Registers owner and returns jwt refresh and access tokens.
    /// Returns raw <see cref="HttpResponseMessage"/> for tests that assert on failures.
    /// </summary>
    /// <param name="httpClient">Default implementation of <see cref="HttpClient"/>.</param>
    /// <param name="userName">User name.</param>
    /// <param name="email">User email. Generates a unique email if not specified.</param>
    /// <param name="password">User password.</param>
    /// <param name="confirmPassword">Password confirmation.</param>
    /// <returns> A <see cref="HttpResponseMessage"/> containing HTTP response message including the status code and data.</returns>
    public static async Task<HttpResponseMessage> PostRegisterOwnerAsync(
        this HttpClient httpClient,
        string? userName = null,
        string? email = null,
        string password = DefaultPassword,
        string? confirmPassword = null)
    {
        email ??= TestDataGenerator.GenerateEmailAddress();
        userName ??= $"tester-{Guid.NewGuid()}";

        var response = await httpClient.PostAsJsonAsync("/api/v1/auth/owners/register",
            new { userName, email, password, confirmPassword = confirmPassword ?? password });

        return response;
    }

    /// <summary>
    /// Logins user and returns jwt refresh and access tokens.
    /// </summary>
    /// <param name="httpClient">Default implementation of <see cref="HttpClient"/>.</param>
    /// <param name="email">User email.</param>
    /// <param name="password">User password.</param>
    /// <returns>An <see cref="AuthenticationResponseDto"/> containing authentication information about user.</returns>
    public static async Task<AuthenticationResponseDto> LoginAsync(
        this HttpClient httpClient,
        string email,
        string password = DefaultPassword)
    {
        var response = await httpClient.PostAsJsonAsync("/api/v1/auth/login",
            new { email, password });

        response.EnsureSuccessStatusCode();

        return (await response.Content.ReadFromJsonAsync<AuthenticationResponseDto>())!;
    }

    /// <summary>
    /// Logins user and returns jwt refresh and access tokens.
    /// Returns raw <see cref="HttpResponseMessage"/> for tests that assert on failures.
    /// </summary>
    /// <param name="httpClient">Default implementation of <see cref="HttpClient"/>.</param>
    /// <param name="email">User email.</param>
    /// <param name="password">User password.</param>
    /// <returns> A <see cref="HttpResponseMessage"/> containing HTTP response message including the status code and data.</returns>
    public static async Task<HttpResponseMessage> PostLoginAsync(
        this HttpClient httpClient,
        string email,
        string password = DefaultPassword)
    {
        var response = await httpClient.PostAsJsonAsync("/api/v1/auth/login",
            new { email, password });

        return response;
    }

    /// <summary>
    /// Exchanges the given refresh token for a new access token and returns the updated authentication information.
    /// </summary>
    /// <param name="httpClient">Default implementation of <see cref="HttpClient"/>.</param>
    /// <param name="refreshToken">JWT refresh token.</param>
    /// <returns>An <see cref="AuthenticationResponseDto"/> containing authentication information about user.</returns>
    public static async Task<AuthenticationResponseDto> RefreshAsync(this HttpClient httpClient, string refreshToken)
    {
        var response = await httpClient.PostAsJsonAsync("/api/v1/auth/refresh",
            new { refreshToken });

        response.EnsureSuccessStatusCode();

        return (await response.Content.ReadFromJsonAsync<AuthenticationResponseDto>())!;
    }

    /// <summary>
    /// Exchanges the given refresh token for a new access token and returns the updated authentication information.
    /// Returns raw <see cref="HttpResponseMessage"/> for tests that assert on failures.
    /// </summary>
    /// <param name="httpClient">Default implementation of <see cref="HttpClient"/>.</param>
    /// <param name="refreshToken">JWT refresh token.</param>
    /// <returns> A <see cref="HttpResponseMessage"/> containing HTTP response message including the status code and data.</returns>
    public static async Task<HttpResponseMessage> PostRefreshAsync(this HttpClient httpClient, string refreshToken)
    {
        var response = await httpClient.PostAsJsonAsync("/api/v1/auth/refresh",
            new { refreshToken });

        return response;
    }

    /// <summary>
    /// Revokes the given refresh token.
    /// Returns raw <see cref="HttpResponseMessage"/> for tests that assert on failures.
    /// </summary>
    /// <param name="httpClient">Default implementation of <see cref="HttpClient"/>.</param>
    /// <param name="refreshToken">JWT refresh token.</param>
    /// <param name="reason">Reason for revoking the token.</param>
    /// <returns> A <see cref="HttpResponseMessage"/> containing HTTP response message including the status code and data.</returns>
    public static async Task<HttpResponseMessage> PostRevokeAsync(
        this HttpClient httpClient,
        string refreshToken,
        string? reason = null)
    {
        var response = await httpClient.PostAsJsonAsync("/api/v1/auth/revoke",
            new { refreshToken, reason });

        return response;
    }

    /// <summary>
    /// Resends the verification email.
    /// Returns raw <see cref="HttpResponseMessage"/> for tests that assert on failures.
    /// </summary>
    /// <param name="httpClient">Default implementation of <see cref="HttpClient"/>.</param>
    /// <param name="email">User email.</param>
    /// <returns> A <see cref="HttpResponseMessage"/> containing HTTP response message including the status code and data.</returns>
    public static Task<HttpResponseMessage> PostResendEmailVerificationAsync(this HttpClient httpClient, string email)
    {
        return httpClient.PostAsJsonAsync("/api/v1/auth/verify-email/resend", new { email });
    }

    /// <summary>
    /// Sends the email with reset password link.
    /// Returns raw <see cref="HttpResponseMessage"/> for tests that assert on failures.
    /// </summary>
    /// <param name="httpClient">Default implementation of <see cref="HttpClient"/>.</param>
    /// <param name="email">User email.</param>
    /// <returns> A <see cref="HttpResponseMessage"/> containing HTTP response message including the status code and data.</returns>
    public static Task<HttpResponseMessage> PostForgotPasswordAsync(this HttpClient httpClient, string email)
    {
        return httpClient.PostAsJsonAsync("/api/v1/auth/forgot-password", new { email });
    }

    /// <summary>
    /// Resets the password.
    /// Returns raw <see cref="HttpResponseMessage"/> for tests that assert on failures.
    /// </summary>
    /// <param name="httpClient">Default implementation of <see cref="HttpClient"/>.</param>
    /// <param name="userId">User Id.</param>
    /// <param name="resetToken">Password reset token.</param>
    /// <param name="newPassword">New password.</param>
    /// <param name="confirmPassword">Password confirmation. Should be identical to new password.</param>
    /// <returns> A <see cref="HttpResponseMessage"/> containing HTTP response message including the status code and data.</returns>
    public static Task<HttpResponseMessage> PostResetPasswordAsync(
        this HttpClient httpClient,
        Guid userId,
        string resetToken,
        string newPassword = DefaultNewPassword,
        string? confirmPassword = null)
    {
        return httpClient.PostAsJsonAsync(
            "/api/v1/auth/reset-password",
            new { userId, resetToken, newPassword, confirmPassword = confirmPassword ?? newPassword });
    }

    /// <summary>
    /// Confirms the email change.
    /// Returns raw <see cref="HttpResponseMessage"/> for tests that assert on failures.
    /// </summary>
    /// <param name="httpClient">Default implementation of <see cref="HttpClient"/>.</param>
    /// <param name="userId">User Id.</param>
    /// <param name="newEmail">New email address.</param>
    /// <param name="changeToken">Change email token.</param>
    /// <returns> A <see cref="HttpResponseMessage"/> containing HTTP response message including the status code and data.</returns>
    public static Task<HttpResponseMessage> PostConfirmEmailChangeAsync(
        this HttpClient httpClient,
        Guid userId,
        string newEmail,
        string changeToken)
    {
        return httpClient.PostAsJsonAsync(
            "/api/v1/auth/email/confirm-email-change",
            new { userId, newEmail, changeToken });
    }

    /// <summary>
    /// Reauthenticates the user and returns the scoped jwt access token.
    /// </summary>
    /// <param name="httpClient">Default implementation of <see cref="HttpClient"/>.</param>
    /// <param name="currentPassword">User's current password.</param>
    /// <returns>A <see cref="ReauthenticationResponseDto"/> containing authentication information about user.</returns>
    public static async Task<ReauthenticationResponseDto> ReauthenticateAsync(
        this HttpClient httpClient,
        string currentPassword = DefaultPassword)
    {
        var response = await httpClient.PostReauthenticateAsync(currentPassword);

        response.EnsureSuccessStatusCode();

        return (await response.Content.ReadFromJsonAsync<ReauthenticationResponseDto>())!;
    }

    /// <summary>
    /// Reauthenticates the user and returns the scoped jwt access token.
    /// Returns raw <see cref="HttpResponseMessage"/> for tests that assert on failures.
    /// </summary>
    /// <param name="httpClient">Default implementation of <see cref="HttpClient"/>.</param>
    /// <param name="currentPassword">User's current password.</param>
    /// <returns> A <see cref="HttpResponseMessage"/> containing HTTP response message including the status code and data.</returns>
    public static Task<HttpResponseMessage> PostReauthenticateAsync(
        this HttpClient httpClient,
        string currentPassword = DefaultPassword)
    {
        return httpClient.PostAsJsonAsync(
            "/api/v1/auth/reauthenticate",
            new { currentPassword });
    }
}
