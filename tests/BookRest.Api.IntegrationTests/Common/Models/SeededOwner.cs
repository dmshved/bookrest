namespace BookRest.Api.IntegrationTests.Common.Models;

public sealed record SeededOwner(
    Guid UserId,
    string UserName,
    string Email);
