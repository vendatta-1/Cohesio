using Cohesio.BuildingBlocks.Application.Abstractions.DomainEvents;
using Cohesio.BuildingBlocks.Application.Persistence;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.BuildingBlocks.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Cohesio.BuildingBlocks.Infrastructure.Persistence;

/// <summary>
/// Coordinates saving changes and dispatching pending domain events for a module-owned DbContext.
/// </summary>
/// <typeparam name="TContext">The module-owned database context type.</typeparam>
public class UnitOfWork<TContext>(
    TContext dbContext,
    IDomainEventDispatcher domainEventDispatcher) : IUnitOfWork
    where TContext : DbContext
{
    private const int MaxDispatchIterations = 10;

    public async Task<Result> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var startedTransaction = dbContext.Database.CurrentTransaction is null && dbContext.Database.IsRelational();
        await using var transaction = startedTransaction
            ? await dbContext.Database.BeginTransactionAsync(cancellationToken)
            : null;

        try
        {
            await DispatchDomainEventsAsync(cancellationToken);

            await dbContext.SaveChangesAsync(cancellationToken);

            if (transaction is not null)
            {
                await transaction.CommitAsync(cancellationToken);
            }

            return Result.Success();
        }
        catch
        {
            if (transaction is not null)
            {
                await transaction.RollbackAsync(cancellationToken);
            }

            throw;
        }
    }

    private async Task DispatchDomainEventsAsync(CancellationToken cancellationToken)
    {
        var iteration = 0;

        while (true)
        {
            var aggregatesWithEvents = dbContext.ChangeTracker
                .Entries<IHasDomainEvents>()
                .Select(entry => entry.Entity)
                .Where(aggregate => aggregate.GetDomainEvents().Count > 0)
                .ToList();

            if (aggregatesWithEvents.Count == 0)
                break;

            if (++iteration > MaxDispatchIterations)
            {
                throw new InvalidOperationException(
                    $"Domain event dispatch exceeded the maximum depth of {MaxDispatchIterations} iterations.");
            }

            var events = aggregatesWithEvents
                .SelectMany(aggregate => aggregate.GetDomainEvents())
                .ToList();

            foreach (var aggregate in aggregatesWithEvents)
            {
                aggregate.ClearDomainEvents();
            }

            await domainEventDispatcher.DispatchAsync(events, cancellationToken);
        }
    }
}
