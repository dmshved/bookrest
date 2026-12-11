using BookRest.Application.Features.Owners.Common;
using BookRest.Application.Features.Owners.Services;
using BookRest.Domain.Shared;

namespace BookRest.Application.Features.Owners.Queries.GetOwnerProfileById;

public class GetOwnerProfileByIdQueryHandler : IQueryHandler<GetOwnerProfileByIdQuery, OwnerProfileResponseDto>
{
    private readonly OwnerProfileReader _profileReader;

    public GetOwnerProfileByIdQueryHandler(
        OwnerProfileReader profileReader)
    {
        _profileReader = profileReader;
    }

    public Task<Result<OwnerProfileResponseDto>> Handle(GetOwnerProfileByIdQuery request, CancellationToken cancellationToken)
    {
        return _profileReader.ReadAsync(request.ApplicationUserId, cancellationToken);
    }
}
