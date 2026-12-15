using Cohesio.BuildingBlocks.Application.Results;

namespace Cohesio.BuildingBlocks.Application.Presistance;

public interface IUnitOfWork
{
    Task<Result> SaveChangesAsync(
        CancellationToken cancellationToken = default);
}