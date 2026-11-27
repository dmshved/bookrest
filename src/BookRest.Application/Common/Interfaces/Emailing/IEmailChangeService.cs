using BookRest.Domain.Shared;

namespace BookRest.Application.Common.Interfaces.Emailing;

public interface IEmailChangeService
{
    Task<Result> SendAsync(Guid applicationUserId, string email, CancellationToken cancellationToken = default);
}
