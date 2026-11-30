namespace BookRest.Api.IntegrationTests.Common.Models.Emailing;

public sealed record EmailChangeLink(
    string PageUrl,
    Guid ApplicationUserId,
    string NewEmail,
    string ChangeToken);
