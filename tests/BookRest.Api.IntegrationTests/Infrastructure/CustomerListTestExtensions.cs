using System.Net.Http.Json;
using BookRest.Api.IntegrationTests.Common.Models;
using BookRest.Api.IntegrationTests.Infrastructure.Helpers;
using BookRest.Application.Features.Authentication.Common;
using BookRest.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NodaTime;

namespace BookRest.Api.IntegrationTests.Infrastructure;

internal static class CustomerListTestExtensions
{
    /// <summary>
    /// Seeds the provided amount of customers in the database with specific tag.
    /// </summary>
    /// <param name="factory">The test web application factory.</param>
    /// <param name="tag">The unique tag used to generate customer usernames.</param>
    /// <param name="count">The number of customers to register.</param>
    /// <param name="startIndex">The starting index for generating customer usernames.</param>
    /// <returns></returns>
    public static async Task<IReadOnlyList<SeededCustomer>> RegisterCustomersAsync(
        this BookRestWebApplicationFactory factory,
        string tag,
        int count,
        int startIndex = 1)
    {
        var client = factory.CreateClient();
        var customers = new List<SeededCustomer>();

        for (int i = startIndex; i < startIndex + count; i++)
        {
            // Format numbers with D2 so I'll have numbers like: 01, 02, 03 ... 10, 11, 12
            var userName = $"{tag}-{i:D2}";
            var email = TestDataGenerator.GenerateEmailAddress();

            // Register customer
            var registerResponse = await client.PostRegisterCustomerAsync(userName: userName, email: email);
            registerResponse.EnsureSuccessStatusCode();

            // Get authentication data
            var authResponse = (await registerResponse.Content.ReadFromJsonAsync<AuthenticationResponseDto>())!;

            // Create seeded customer
            var customer = new SeededCustomer(
                UserId: authResponse.UserId,
                UserName: userName,
                Email: email);

            // Add seeded customer to the list
            customers.Add(customer);
        }

        return customers;
    }

    /// <summary>
    /// Sets the creation timestamp for the customers.
    /// </summary>
    /// <param name="factory">The test web application factory.</param>
    /// <param name="userIds">Ids of customers which creation timestamp should be specified.</param>
    /// <param name="createdAt">Creation timestamp that should be specified for customers.</param>
    public static async Task SetCustomersCreatedAtAsync(
        this BookRestWebApplicationFactory factory,
        IEnumerable<Guid> userIds,
        Instant createdAt)
    {
        using var scope = factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var ids = userIds.ToArray();

        // Update 'CreatedAt' timestamp for all customers whose 'ApplicationUserId' matches any id in the 'ids' array.
        await context.Database.ExecuteSqlInterpolatedAsync(
            $"""UPDATE "Customers" SET "CreatedAt" = {createdAt} WHERE "ApplicationUserId" = ANY({ids})""");
    }
}
