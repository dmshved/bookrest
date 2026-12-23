namespace BookRest.Application.Features.Customers.Common;

public sealed record GetCustomerListRequestDto
{
    public string? Search { get; init; }
    public int? PageSize { get; init; }
    public string? SortBy { get; init; }
    public string? SortDirection { get; init; }
    public string? Cursor { get; init; }
}
