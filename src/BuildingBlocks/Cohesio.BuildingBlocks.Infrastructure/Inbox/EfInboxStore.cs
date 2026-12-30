using System;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Inbox;
using Cohesio.BuildingBlocks.Application.Abstractions.Time;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Cohesio.BuildingBlocks.Infrastructure.Inbox;

/// <summary>
/// EF Core implementation of <see cref="IInboxStore"/> providing idempotent message deduplication
/// keyed on <c>(ConsumerName, MessageId)</c> inside the owning module's <typeparamref name="TContext"/>.
/// </summary>
public sealed class EfInboxStore<TContext>(
    TContext dbContext,
    IClock clock) : IInboxStore
    where TContext : DbContext
{
    /// <inheritdoc />
    public async Task<InboxAcquisitionStatus> TryBeginProcessAsync(
        string consumerName,
        Guid messageId,
        string messageType,
        int schemaVersion,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(consumerName);
        var normalizedConsumer = consumerName.Trim();

        var existing = await dbContext.Set<InboxMessage>()
            .SingleOrDefaultAsync(
                x => x.ConsumerName == normalizedConsumer && x.MessageId == messageId,
                cancellationToken);

        if (existing is not null)
        {
            if (existing.Status == InboxMessageStatus.Processed)
                return InboxAcquisitionStatus.AlreadyProcessed;

            if (existing.Status == InboxMessageStatus.Received)
                return InboxAcquisitionStatus.AlreadyProcessing;

            existing.ResetForRetry(clock.UtcNow);
            await dbContext.SaveChangesAsync(cancellationToken);
            return InboxAcquisitionStatus.Acquired;
        }

        var record = InboxMessage.Create(
            normalizedConsumer,
            messageId,
            messageType,
            schemaVersion,
            clock.UtcNow);

        dbContext.Set<InboxMessage>().Add(record);

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            return InboxAcquisitionStatus.Acquired;
        }
        catch (DbUpdateException ex)
            when (ex.GetBaseException() is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            dbContext.Entry(record).State = EntityState.Detached;

            var concurrent = await dbContext.Set<InboxMessage>()
                .SingleOrDefaultAsync(
                    x => x.ConsumerName == normalizedConsumer && x.MessageId == messageId,
                    cancellationToken);

            return concurrent?.Status == InboxMessageStatus.Processed
                ? InboxAcquisitionStatus.AlreadyProcessed
                : InboxAcquisitionStatus.AlreadyProcessing;
        }
    }

    /// <inheritdoc />
    public async Task MarkProcessedAsync(
        string consumerName,
        Guid messageId,
        CancellationToken cancellationToken = default)
    {
        var normalizedConsumer = consumerName.Trim();
        var record = await dbContext.Set<InboxMessage>()
            .SingleOrDefaultAsync(
                x => x.ConsumerName == normalizedConsumer && x.MessageId == messageId,
                cancellationToken);

        if (record is null)
            return;

        record.MarkProcessed(clock.UtcNow);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task MarkFailedAsync(
        string consumerName,
        Guid messageId,
        string error,
        CancellationToken cancellationToken = default)
    {
        var normalizedConsumer = consumerName.Trim();
        var record = await dbContext.Set<InboxMessage>()
            .SingleOrDefaultAsync(
                x => x.ConsumerName == normalizedConsumer && x.MessageId == messageId,
                cancellationToken);

        if (record is null)
            return;

        record.MarkFailed(error);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
