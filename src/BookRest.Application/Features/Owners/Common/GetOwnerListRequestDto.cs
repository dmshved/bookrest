namespace BookRest.Application.Features.Owners.Common;

public sealed record GetOwnerListRequestDto
{
    public string? Search { get; init; }
    public int? PageSize { get; init; }
    public string? SortBy { get; init; }
    public string? SortDirection { get; init; }
    public string? Cursor { get; init; }
}
