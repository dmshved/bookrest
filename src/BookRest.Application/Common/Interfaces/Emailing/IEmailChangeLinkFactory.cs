namespace BookRest.Application.Common.Interfaces.Emailing;

public interface IEmailChangeLinkFactory
{
    string Create(Guid applicationUserId, string newEmail, string confirmationToken);
}
