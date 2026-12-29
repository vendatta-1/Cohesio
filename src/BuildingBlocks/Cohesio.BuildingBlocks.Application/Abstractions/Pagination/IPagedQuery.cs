namespace Cohesio.BuildingBlocks.Application.Abstractions.Pagination;

/// <summary>
/// Defines a query that requests a specific page of results.
/// </summary>
public interface IPagedQuery
{
    /// <summary>Gets the positive page number and page size requested by the query.</summary>
    PaginationRequest Pagination { get; }
}

 