using System.Net.Http.Json;

namespace BookRest.Api.IntegrationTests.Infrastructure;

internal static class OwnersHttpClientExtensions
{
    /// <summary>
    /// Updates the owner profile.
    /// </summary>
    /// <param name="httpClient">Default implementation of <see cref="HttpClient"/>.</param>
    /// <param name="userName">New user name.</param>
    /// <returns> A <see cref="HttpResponseMessage"/> containing HTTP response message including the status code and data.</returns>
    public static async Task<HttpResponseMessage> PutUpdateOwnerProfileAsync(this HttpClient httpClient, string? userName = null)
    {
        // Keep username unique
        userName ??= $"updated-name-{Guid.NewGuid()}";

        var response = await httpClient.PutAsJsonAsync("/api/v1/owners/me",
            new { userName });

        return response;
    }

    /// <summary>
    /// Gets the owner profile.
    /// </summary>
    /// <param name="httpClient">Default implementation of <see cref="HttpClient"/>.</param>
    /// <returns> A <see cref="HttpResponseMessage"/> containing HTTP response message including the status code and data.</returns>
    public static async Task<HttpResponseMessage> GetMyOwnerProfileAsync(this HttpClient httpClient)
    {
        var response = await httpClient.GetAsync("/api/v1/owners/me");

        return response;
    }

    /// <summary>
    /// Gets the owner profile by id.
    /// </summary>
    /// <param name="httpClient">Default implementation of <see cref="HttpClient"/>.</param>
    /// <param name="userId">User id.</param>
    /// <returns> A <see cref="HttpResponseMessage"/> containing HTTP response message including the status code and data.</returns>
    public static async Task<HttpResponseMessage> GetOwnerProfileByIdAsync(this HttpClient httpClient, Guid userId)
    {
        var response = await httpClient.GetAsync($"/api/v1/owners/{userId}");

        return response;
    }
}
