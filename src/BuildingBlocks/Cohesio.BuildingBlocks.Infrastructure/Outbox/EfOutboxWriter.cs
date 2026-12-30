using System;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Outbox;
using Microsoft.EntityFrameworkCore;

namespace Cohesio.BuildingBlocks.Infrastructure.Outbox;

/// <summary>
/// EF Core implementation of <see cref="IOutboxWriter"/> that appends <see cref="OutboxMessage"/> rows
/// into the owning module's <typeparamref name="TContext"/> so they commit atomically with business state changes.
/// </summary>
public sealed class EfOutboxWriter<TContext>(TContext dbContext) : IOutboxWriter
    where TContext : DbContext
{
    /// <inheritdoc />
    public Task EnqueueAsync(OutboxMessage message, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(message);
        dbContext.Set<OutboxMessage>().Add(message);
        return Task.CompletedTask;
    }
}
