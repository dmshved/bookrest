using BookRest.Application.Features.Owners.Common;

namespace BookRest.Application.Features.Owners.Queries.GetMyOwnerProfile;

public record GetMyOwnerProfileQuery() : IQuery<OwnerProfileResponseDto>;
