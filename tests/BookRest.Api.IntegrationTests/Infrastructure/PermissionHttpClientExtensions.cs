using System.Net.Http.Json;

namespace BookRest.Api.IntegrationTests.Infrastructure;

internal static class PermissionHttpClientExtensions
{
    /// <summary>
    /// Grants a permission to the role.
    /// Returns raw <see cref="HttpResponseMessage"/> for tests that assert on failures.
    /// </summary>
    /// <param name="httpClient">Default implementation of <see cref="HttpClient"/>.</param>
    /// <param name="roleName">The name of the role.</param>
    /// <param name="permissionName">The name of the permission.</param>
    /// <returns> A <see cref="HttpResponseMessage"/> containing HTTP response message including the status code and data.</returns>
    public static Task<HttpResponseMessage> PostGrantPermissionAsync(
        this HttpClient httpClient,
        string roleName,
        string permissionName)
    {
        return httpClient.PostAsJsonAsync(PermissionUrl(roleName), new { permissionName });
    }

    /// <summary>
    /// Revokes a permission to role.
    /// Returns raw <see cref="HttpResponseMessage"/> for tests that assert on failures.
    /// </summary>
    /// <param name="httpClient">Default implementation of <see cref="HttpClient"/>.</param>
    /// <param name="roleName">The name of the role.</param>
    /// <param name="permissionName">The name of the permission.</param>
    /// <returns> A <see cref="HttpResponseMessage"/> containing HTTP response message including the status code and data.</returns>
    public static async Task<HttpResponseMessage> DeleteRevokePermissionAsync(
        this HttpClient httpClient,
        string roleName,
        string permissionName)
    {
        using var request = new HttpRequestMessage(HttpMethod.Delete, PermissionUrl(roleName));
        request.Content = JsonContent.Create(new { permissionName });

        return await httpClient.SendAsync(request);
    }

    private static string PermissionUrl(string roleName) => $"/api/v1/admin/roles/{Uri.EscapeDataString(roleName)}/permissions";
}
