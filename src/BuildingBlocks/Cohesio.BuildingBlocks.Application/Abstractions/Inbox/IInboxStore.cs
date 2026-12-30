using System;
using System.Threading;
using System.Threading.Tasks;

namespace Cohesio.BuildingBlocks.Application.Abstractions.Inbox;

/// <summary>
/// Persistence port managing module-owned Inbox deduplication records for idempotent message consumption.
/// </summary>
public interface IInboxStore
{
    /// <summary>
    /// Attempts to register <paramref name="messageId"/> for <paramref name="consumerName"/>.
    /// Returns <see cref="InboxAcquisitionStatus.AlreadyProcessed"/> if previously completed so the consumer skips duplicate side effects.
    /// </summary>
    Task<InboxAcquisitionStatus> TryBeginProcessAsync(
        string consumerName,
        Guid messageId,
        string messageType,
        int schemaVersion,
        CancellationToken cancellationToken = default);

    /// <summary>Marks the Inbox record for <c>(consumerName, messageId)</c> as processed.</summary>
    Task MarkProcessedAsync(
        string consumerName,
        Guid messageId,
        CancellationToken cancellationToken = default);

    /// <summary>Marks the Inbox record for <c>(consumerName, messageId)</c> as failed with sanitized diagnostic details.</summary>
    Task MarkFailedAsync(
        string consumerName,
        Guid messageId,
        string error,
        CancellationToken cancellationToken = default);
}
