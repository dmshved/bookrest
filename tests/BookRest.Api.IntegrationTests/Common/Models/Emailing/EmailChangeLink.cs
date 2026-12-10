namespace BookRest.Api.IntegrationTests.Common.Models.Emailing;

public sealed record EmailChangeLink(
    string PageUrl,
    Guid UserId,
    string NewEmail,
    string ChangeToken);
