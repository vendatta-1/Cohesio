namespace Cohesio.BuildingBlocks.Application.Abstractions.Pagination;

public interface IPagedQuery
{
    PaginationRequest Pagination { get; }
}