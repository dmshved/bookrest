namespace BookRest.Api.IntegrationTests.Common.Models;

public sealed record SeededCustomer(
    Guid UserId,
    string UserName,
    string Email);
