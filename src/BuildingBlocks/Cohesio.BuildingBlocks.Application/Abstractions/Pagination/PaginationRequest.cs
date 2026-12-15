namespace Cohesio.BuildingBlocks.Application.Abstractions.Pagination;

public sealed record PaginationRequest
{
    public int PageNumber { get; }

    public int PageSize { get; }

    public PaginationRequest(int pageNumber, int pageSize)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(pageNumber);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(pageSize);

        PageNumber = pageNumber;
        PageSize = pageSize;
    }
}