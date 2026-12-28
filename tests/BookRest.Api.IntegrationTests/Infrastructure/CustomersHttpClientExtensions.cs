using System.Net.Http.Json;

namespace BookRest.Api.IntegrationTests.Infrastructure;

internal static class CustomersHttpClientExtensions
{
    private const string BaseUrl = "/api/v1/customers";

    /// <summary>
    /// Updates the customer profile.
    /// </summary>
    /// <param name="httpClient">Default implementation of <see cref="HttpClient"/>.</param>
    /// <param name="userName">New user name.</param>
    /// <returns> A <see cref="HttpResponseMessage"/> containing HTTP response message including the status code and data.</returns>
    public static async Task<HttpResponseMessage> PutUpdateCustomerProfileAsync(this HttpClient httpClient, string? userName = null)
    {
        // Keep username unique
        userName ??= $"updated-name-{Guid.NewGuid()}";

        var response = await httpClient.PutAsJsonAsync($"{BaseUrl}/me",
            new { userName });

        return response;
    }

    /// <summary>
    /// Gets the customer profile.
    /// </summary>
    /// <param name="httpClient">Default implementation of <see cref="HttpClient"/>.</param>
    /// <returns> A <see cref="HttpResponseMessage"/> containing HTTP response message including the status code and data.</returns>
    public static async Task<HttpResponseMessage> GetMyCustomerProfileAsync(this HttpClient httpClient)
    {
        var response = await httpClient.GetAsync($"{BaseUrl}/me");

        return response;
    }

    /// <summary>
    /// Gets the customer profile by id.
    /// </summary>
    /// <param name="httpClient">Default implementation of <see cref="HttpClient"/>.</param>
    /// <param name="userId">User id.</param>
    /// <returns> A <see cref="HttpResponseMessage"/> containing HTTP response message including the status code and data.</returns>
    public static async Task<HttpResponseMessage> GetCustomerProfileByIdAsync(this HttpClient httpClient, Guid userId)
    {
        var response = await httpClient.GetAsync($"{BaseUrl}/{userId}");

        return response;
    }

    /// <summary>
    /// Gets the cursor-based paginated list of customers.
    /// </summary>
    /// <param name="httpClient">Default implementation of <see cref="HttpClient"/>.</param>
    /// <param name="search">The search term.</param>
    /// <param name="pageSize">The page size.</param>
    /// <param name="sortBy">The sort by term (createdAt timestamp).</param>
    /// <param name="sortDirection">The sort direction (ascending - 'asc' or descending 'desc' only).</param>
    /// <param name="cursor">The cursor that points to the last item.</param>
    /// <returns> A <see cref="HttpResponseMessage"/> containing HTTP response message including the status code and data.</returns>
    public static Task<HttpResponseMessage> GetCustomerListAsync(
        this HttpClient httpClient,
        string? search = null,
        int? pageSize = null,
        string? sortBy = null,
        string? sortDirection = null,
        string? cursor = null)
    {
        var urlParts = new List<string>();

        if (search != null) urlParts.Add($"search={Uri.EscapeDataString(search)}");
        if (pageSize != null) urlParts.Add($"pageSize={pageSize}");
        if (sortBy != null) urlParts.Add($"sortBy={Uri.EscapeDataString(sortBy)}");
        if (sortDirection != null) urlParts.Add($"sortDirection={Uri.EscapeDataString(sortDirection)}");
        if (cursor != null) urlParts.Add($"cursor={Uri.EscapeDataString(cursor)}");

        return httpClient.GetAsync(urlParts.Count == 0 ? BaseUrl : $"{BaseUrl}?{string.Join('&', urlParts)}");
    }
}
