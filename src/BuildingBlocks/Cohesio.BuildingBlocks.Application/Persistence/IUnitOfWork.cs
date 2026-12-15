using Cohesio.BuildingBlocks.Application.Results;

namespace Cohesio.BuildingBlocks.Application.Persistence;

/// <summary>
/// Defines a unit of work that persists changes made during an application operation.
/// </summary>
public interface IUnitOfWork
{
    /// <summary>
    /// Asynchronously saves pending changes.
    /// </summary>
    /// <param name="cancellationToken">A token that can cancel the save operation.</param>
    /// <returns>A task containing the result of the save operation.</returns>
    Task<Result> SaveChangesAsync(
        CancellationToken cancellationToken = default);
}