using System;

namespace Cohesio.BuildingBlocks.Application.Abstractions.Inbox;

/// <summary>
/// Module-owned Inbox deduplication record enforcing <c>UNIQUE (ConsumerName, MessageId)</c>
/// so consumers remain strictly idempotent under at-least-once delivery.
/// </summary>
public sealed class InboxMessage
{
    /// <summary>Parameterless constructor required by EF Core materialization.</summary>
    private InboxMessage()
    {
        ConsumerName = string.Empty;
        MessageType = string.Empty;
    }

    private InboxMessage(
        Guid id,
        string consumerName,
        Guid messageId,
        string messageType,
        int schemaVersion,
        DateTimeOffset receivedAtUtc)
    {
        Id = id;
        ConsumerName = consumerName;
        MessageId = messageId;
        MessageType = messageType;
        SchemaVersion = schemaVersion;
        ReceivedAtUtc = receivedAtUtc;
        Status = InboxMessageStatus.Received;
    }

    /// <summary>Gets the surrogate primary key of the Inbox record.</summary>
    public Guid Id { get; private set; }

    /// <summary>Gets the logical consumer or handler name.</summary>
    public string ConsumerName { get; private set; }

    /// <summary>Gets the stable upstream message identifier.</summary>
    public Guid MessageId { get; private set; }

    /// <summary>Gets the contract message type.</summary>
    public string MessageType { get; private set; }

    /// <summary>Gets the contract schema version.</summary>
    public int SchemaVersion { get; private set; }

    /// <summary>Gets the UTC timestamp when the message was first received.</summary>
    public DateTimeOffset ReceivedAtUtc { get; private set; }

    /// <summary>Gets the UTC timestamp when processing completed, if processed.</summary>
    public DateTimeOffset? ProcessedAtUtc { get; private set; }

    /// <summary>Gets the current processing status.</summary>
    public InboxMessageStatus Status { get; private set; }

    /// <summary>Gets the sanitized diagnostic error if processing failed.</summary>
    public string? Error { get; private set; }

    /// <summary>Creates a new <see cref="InboxMessage"/> entry in the <see cref="InboxMessageStatus.Received"/> state.</summary>
    public static InboxMessage Create(
        string consumerName,
        Guid messageId,
        string messageType,
        int schemaVersion,
        DateTimeOffset receivedAtUtc)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(consumerName);
        if (messageId == Guid.Empty)
            throw new ArgumentException("MessageId cannot be empty.", nameof(messageId));
        ArgumentException.ThrowIfNullOrWhiteSpace(messageType);
        if (schemaVersion <= 0)
            throw new ArgumentOutOfRangeException(nameof(schemaVersion), "SchemaVersion must be positive.");

        return new InboxMessage(
            Guid.NewGuid(),
            consumerName.Trim(),
            messageId,
            messageType.Trim(),
            schemaVersion,
            receivedAtUtc.ToUniversalTime());
    }

    /// <summary>Marks the Inbox record as successfully processed.</summary>
    public void MarkProcessed(DateTimeOffset utcNow)
    {
        Status = InboxMessageStatus.Processed;
        ProcessedAtUtc = utcNow.ToUniversalTime();
        Error = null;
    }

    /// <summary>Records a processing failure on the Inbox record.</summary>
    public void MarkFailed(string error)
    {
        Status = InboxMessageStatus.Failed;
        var trimmed = string.IsNullOrWhiteSpace(error) ? "Unknown inbox error." : error.Trim();
        Error = trimmed.Length <= 2000 ? trimmed : trimmed[..2000];
    }

    /// <summary>Re-arms a previously failed Inbox record for retry.</summary>
    public void ResetForRetry(DateTimeOffset utcNow)
    {
        Status = InboxMessageStatus.Received;
        ReceivedAtUtc = utcNow.ToUniversalTime();
        Error = null;
    }
}
