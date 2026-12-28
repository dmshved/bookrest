using System.Net.Http.Json;
using BookRest.Api.IntegrationTests.Common.Models;
using BookRest.Api.IntegrationTests.Infrastructure.Helpers;
using BookRest.Application.Features.Authentication.Common;
using BookRest.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NodaTime;

namespace BookRest.Api.IntegrationTests.Infrastructure;

internal static class OwnerListTestExtensions
{
    /// <summary>
    /// Seeds the provided amount of owners in the database with specific tag.
    /// </summary>
    /// <param name="factory">The test web application factory.</param>
    /// <param name="tag">The unique tag used to generate owner usernames.</param>
    /// <param name="count">The number of owners to register.</param>
    /// <param name="startIndex">The starting index for generating owner usernames.</param>
    /// <returns></returns>
    public static async Task<IReadOnlyList<SeededOwner>> RegisterOwnersAsync(
        this BookRestWebApplicationFactory factory,
        string tag,
        int count,
        int startIndex = 1)
    {
        var client = factory.CreateClient();
        var owners = new List<SeededOwner>();

        for (int i = startIndex; i < startIndex + count; i++)
        {
            // Format numbers with D2 so I'll have numbers like: 01, 02, 03 ... 10, 11, 12
            var userName = $"{tag}-{i:D2}";
            var email = TestDataGenerator.GenerateEmailAddress();

            // Register owner
            var registerResponse = await client.PostRegisterOwnerAsync(userName: userName, email: email);
            registerResponse.EnsureSuccessStatusCode();

            // Get authentication data
            var authResponse = (await registerResponse.Content.ReadFromJsonAsync<AuthenticationResponseDto>())!;

            // Create seeded owner
            var owner = new SeededOwner(
                UserId: authResponse.UserId,
                UserName: userName,
                Email: email);

            // Add seeded owner to the list
            owners.Add(owner);
        }

        return owners;
    }

    /// <summary>
    /// Sets the creation timestamp for the owners.
    /// </summary>
    /// <param name="factory">The test web application factory.</param>
    /// <param name="userIds">Ids of owners which creation timestamp should be specified.</param>
    /// <param name="createdAt">Creation timestamp that should be specified for owners.</param>
    public static async Task SetOwnersCreatedAtAsync(
        this BookRestWebApplicationFactory factory,
        IEnumerable<Guid> userIds,
        Instant createdAt)
    {
        using var scope = factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var ids = userIds.ToArray();

        // Update 'CreatedAt' timestamp for all owners whose 'ApplicationUserId' matches any id in the 'ids' array.
        await context.Database.ExecuteSqlInterpolatedAsync(
            $"""UPDATE "Owners" SET "CreatedAt" = {createdAt} WHERE "ApplicationUserId" = ANY({ids})""");
    }
}
