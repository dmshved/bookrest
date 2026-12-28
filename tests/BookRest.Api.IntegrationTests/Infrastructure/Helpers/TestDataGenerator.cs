namespace BookRest.Api.IntegrationTests.Infrastructure.Helpers;

internal static class TestDataGenerator
{
    /// <summary>
    /// Generates a random email address.
    /// </summary>
    /// <returns>A new email address generated based on a new Guid.</returns>
    public static string GenerateEmailAddress() => $"{Guid.NewGuid()}@gmail.com";

    /// <summary>
    /// Generates a new tag.
    /// </summary>
    /// <returns>An 8-character code generated based on a new Guid.</returns>
    public static string GenerateTag() => Guid.NewGuid().ToString("N")[..8];
}
