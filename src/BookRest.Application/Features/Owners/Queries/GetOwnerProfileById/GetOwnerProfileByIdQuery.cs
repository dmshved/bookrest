using BookRest.Application.Features.Owners.Common;

namespace BookRest.Application.Features.Owners.Queries.GetOwnerProfileById;

public sealed record GetOwnerProfileByIdQuery(Guid ApplicationUserId) : IQuery<OwnerProfileResponseDto>;
