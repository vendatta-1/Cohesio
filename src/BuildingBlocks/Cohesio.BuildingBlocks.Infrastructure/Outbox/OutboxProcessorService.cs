using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Outbox;
using Cohesio.BuildingBlocks.Application.Abstractions.Time;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Cohesio.BuildingBlocks.Infrastructure.Outbox;

/// <summary>
/// Executes one lease-based Outbox dispatch batch for <typeparamref name="TContext"/> following the
/// Cohesio Outbox &amp; Inbox Standard: recovers expired worker leases, claims eligible pending messages,
/// commits the claim before external publication, executes matching <see cref="IOutboxMessageProcessor"/>s
/// outside any open database transaction, and transitions each message to <c>Dispatched</c>, exponential-backoff retry,
/// or <c>DeadLettered</c>.
/// </summary>
public sealed class OutboxProcessorService<TContext>(
    TContext dbContext,
    IEnumerable<IOutboxMessageProcessor> processors,
    IClock clock,
    IOptions<OutboxDispatchOptions> options,
    ILogger<OutboxProcessorService<TContext>> logger)
    where TContext : DbContext
{
    private readonly IReadOnlyList<IOutboxMessageProcessor> _processors = processors.ToList();
    private readonly string _workerId = $"{Environment.MachineName}:{typeof(TContext).Name}:{Guid.NewGuid():N}"[..Math.Min(120, Environment.MachineName.Length + typeof(TContext).Name.Length + 34)];

    /// <summary>
    /// Claims and processes up to <see cref="OutboxDispatchOptions.BatchSize"/> pending outbox messages.
    /// </summary>
    /// <returns>The number of messages claimed and attempted in this batch.</returns>
    public async Task<int> ProcessBatchAsync(CancellationToken cancellationToken = default)
    {
        var cfg = options.Value;
        var now = clock.UtcNow;
        var leaseDuration = TimeSpan.FromSeconds(Math.Max(10, cfg.LeaseDurationSeconds));
        var batchSize = Math.Clamp(cfg.BatchSize, 1, 200);
        var maxAttempts = Math.Max(1, cfg.MaxAttempts);
        var baseRetrySeconds = Math.Max(1, cfg.BaseRetryDelaySeconds);

        // 1. Recover any expired Processing leases from crashed workers
        var expiredLeases = await dbContext.Set<OutboxMessage>()
            .Where(m => m.Status == OutboxMessageStatus.Processing && m.LeaseExpiresAtUtc <= now)
            .Take(batchSize)
            .ToListAsync(cancellationToken);

        if (expiredLeases.Count > 0)
        {
            foreach (var expired in expiredLeases)
                expired.RecoverExpiredLease(now);

            await dbContext.SaveChangesAsync(cancellationToken);
            logger.LogWarning(
                "Recovered {Count} expired Outbox leases for {DbContext}.",
                expiredLeases.Count,
                typeof(TContext).Name);
        }

        // 2. Claim eligible pending messages and commit the lease BEFORE external dispatch
        var pending = await dbContext.Set<OutboxMessage>()
            .Where(m => m.Status == OutboxMessageStatus.Pending && m.NextAttemptAtUtc <= now)
            .OrderBy(m => m.CreatedAtUtc)
            .Take(batchSize)
            .ToListAsync(cancellationToken);

        if (pending.Count == 0)
            return 0;

        foreach (var message in pending)
            message.Claim(_workerId, now, leaseDuration);

        await dbContext.SaveChangesAsync(cancellationToken);

        // 3. Dispatch each claimed message outside any open database transaction
        foreach (var message in pending)
        {
            var matchingProcessors = _processors
                .Where(p => p.CanHandle(message.MessageType))
                .ToList();

            if (matchingProcessors.Count == 0)
            {
                message.MarkDeadLettered($"No IOutboxMessageProcessor registered for message type '{message.MessageType}'.");
                logger.LogError(
                    "Outbox message {MessageId} ({MessageType}) dead-lettered because no processor was registered.",
                    message.Id,
                    message.MessageType);
                continue;
            }

            try
            {
                foreach (var processor in matchingProcessors)
                    await processor.ProcessAsync(message, cancellationToken);

                message.MarkDispatched(clock.UtcNow);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                if (message.AttemptCount >= maxAttempts)
                {
                    message.MarkDeadLettered(ex.Message);
                    logger.LogError(
                        ex,
                        "Outbox message {MessageId} ({MessageType}) exhausted {MaxAttempts} attempts and moved to DeadLettered.",
                        message.Id,
                        message.MessageType,
                        maxAttempts);
                }
                else
                {
                    var backoffSeconds = baseRetrySeconds * Math.Pow(2, Math.Max(0, message.AttemptCount - 1));
                    var jitterMs = Random.Shared.Next(0, 1000);
                    var nextAttemptUtc = clock.UtcNow.AddSeconds(backoffSeconds).AddMilliseconds(jitterMs);
                    message.ScheduleRetry(ex.Message, nextAttemptUtc);

                    logger.LogWarning(
                        ex,
                        "Outbox message {MessageId} ({MessageType}) failed attempt {Attempt}/{MaxAttempts}; scheduled retry at {NextAttemptAtUtc}.",
                        message.Id,
                        message.MessageType,
                        message.AttemptCount,
                        maxAttempts,
                        nextAttemptUtc);
                }
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return pending.Count;
    }
}
