using System;

namespace Cohesio.BuildingBlocks.Application.Abstractions.Outbox;

/// <summary>
/// Persistent Outbox envelope stored atomically in the originating module's database transaction
/// so asynchronous integration events and outbound notifications achieve guaranteed at-least-once delivery.
/// </summary>
public sealed class OutboxMessage
{
    /// <summary>Parameterless constructor required by EF Core materialization.</summary>
    private OutboxMessage()
    {
        MessageType = string.Empty;
        Payload = string.Empty;
    }

    private OutboxMessage(
        Guid id,
        string messageType,
        int schemaVersion,
        string payload,
        DateTimeOffset occurredAtUtc,
        DateTimeOffset createdAtUtc,
        Guid? correlationId,
        Guid? causationId)
    {
        Id = id;
        MessageType = messageType;
        SchemaVersion = schemaVersion;
        Payload = payload;
        OccurredAtUtc = occurredAtUtc;
        CreatedAtUtc = createdAtUtc;
        CorrelationId = correlationId;
        CausationId = causationId;
        Status = OutboxMessageStatus.Pending;
        AttemptCount = 0;
        NextAttemptAtUtc = createdAtUtc;
    }

    /// <summary>Gets the stable unique message identifier used by downstream consumers for Inbox deduplication.</summary>
    public Guid Id { get; private set; }

    /// <summary>Gets the logical contract identifier (e.g. <c>iam.auth.notification.v1</c>).</summary>
    public string MessageType { get; private set; }

    /// <summary>Gets the explicit contract schema version.</summary>
    public int SchemaVersion { get; private set; }

    /// <summary>Gets the UTF-8 JSON serialized message payload.</summary>
    public string Payload { get; private set; }

    /// <summary>Gets the UTC timestamp when the originating domain event or action occurred.</summary>
    public DateTimeOffset OccurredAtUtc { get; private set; }

    /// <summary>Gets the UTC timestamp when the Outbox row was enqueued.</summary>
    public DateTimeOffset CreatedAtUtc { get; private set; }

    /// <summary>Gets the optional distributed correlation identifier.</summary>
    public Guid? CorrelationId { get; private set; }

    /// <summary>Gets the optional causation identifier linking back to the triggering command or event.</summary>
    public Guid? CausationId { get; private set; }

    /// <summary>Gets the current dispatch lifecycle status.</summary>
    public OutboxMessageStatus Status { get; private set; }

    /// <summary>Gets the number of delivery attempts made so far.</summary>
    public int AttemptCount { get; private set; }

    /// <summary>Gets the earliest UTC timestamp when this message may next be claimed.</summary>
    public DateTimeOffset NextAttemptAtUtc { get; private set; }

    /// <summary>Gets the UTC timestamp of the most recent delivery attempt.</summary>
    public DateTimeOffset? LastAttemptAtUtc { get; private set; }

    /// <summary>Gets the sanitized diagnostic error recorded on the last failed attempt.</summary>
    public string? LastError { get; private set; }

    /// <summary>Gets the worker identifier currently holding the processing lease, if any.</summary>
    public string? ClaimedBy { get; private set; }

    /// <summary>Gets the UTC timestamp when the active processing lease expires for crash recovery.</summary>
    public DateTimeOffset? LeaseExpiresAtUtc { get; private set; }

    /// <summary>Gets the UTC timestamp when the message was successfully dispatched.</summary>
    public DateTimeOffset? DispatchedAtUtc { get; private set; }

    /// <summary>Creates a new pending <see cref="OutboxMessage"/> envelope.</summary>
    public static OutboxMessage Create(
        string messageType,
        int schemaVersion,
        string payload,
        DateTimeOffset occurredAtUtc,
        DateTimeOffset createdAtUtc,
        Guid? correlationId = null,
        Guid? causationId = null,
        Guid? id = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(messageType);
        ArgumentException.ThrowIfNullOrWhiteSpace(payload);
        if (schemaVersion <= 0)
            throw new ArgumentOutOfRangeException(nameof(schemaVersion), "SchemaVersion must be positive.");

        var messageId = id.HasValue && id.Value != Guid.Empty ? id.Value : Guid.NewGuid();
        return new OutboxMessage(
            messageId,
            messageType.Trim(),
            schemaVersion,
            payload,
            occurredAtUtc.ToUniversalTime(),
            createdAtUtc.ToUniversalTime(),
            correlationId,
            causationId);
    }

    /// <summary>Claims the message for processing under a bounded worker lease.</summary>
    public void Claim(string workerId, DateTimeOffset utcNow, TimeSpan leaseDuration)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(workerId);
        var now = utcNow.ToUniversalTime();

        Status = OutboxMessageStatus.Processing;
        ClaimedBy = workerId.Trim();
        LeaseExpiresAtUtc = now.Add(leaseDuration);
        LastAttemptAtUtc = now;
        AttemptCount++;
    }

    /// <summary>Marks the message as successfully dispatched and clears lease metadata.</summary>
    public void MarkDispatched(DateTimeOffset utcNow)
    {
        Status = OutboxMessageStatus.Dispatched;
        DispatchedAtUtc = utcNow.ToUniversalTime();
        ClaimedBy = null;
        LeaseExpiresAtUtc = null;
        LastError = null;
    }

    /// <summary>Returns the message to <see cref="OutboxMessageStatus.Pending"/> for retry after a transient failure.</summary>
    public void ScheduleRetry(string error, DateTimeOffset nextAttemptAtUtc)
    {
        Status = OutboxMessageStatus.Pending;
        LastError = TruncateError(error);
        NextAttemptAtUtc = nextAttemptAtUtc.ToUniversalTime();
        ClaimedBy = null;
        LeaseExpiresAtUtc = null;
    }

    /// <summary>Moves the message to <see cref="OutboxMessageStatus.DeadLettered"/> after exhausting retries.</summary>
    public void MarkDeadLettered(string error)
    {
        Status = OutboxMessageStatus.DeadLettered;
        LastError = TruncateError(error);
        ClaimedBy = null;
        LeaseExpiresAtUtc = null;
    }

    /// <summary>Recovers an expired worker lease by returning the message to <see cref="OutboxMessageStatus.Pending"/>.</summary>
    public void RecoverExpiredLease(DateTimeOffset utcNow)
    {
        if (Status != OutboxMessageStatus.Processing)
            return;

        Status = OutboxMessageStatus.Pending;
        ClaimedBy = null;
        LeaseExpiresAtUtc = null;
        NextAttemptAtUtc = utcNow.ToUniversalTime();
    }

    private static string TruncateError(string? error)
    {
        if (string.IsNullOrWhiteSpace(error))
            return "Unknown outbox dispatch error.";

        var trimmed = error.Trim();
        return trimmed.Length <= 2000 ? trimmed : trimmed[..2000];
    }
}
