namespace Cohesio.BuildingBlocks.Application.Abstractions.Outbox;

/// <summary>
/// Operational tuning options for module Outbox dispatch workers (batch size, polling, lease recovery, and retries).
/// </summary>
public sealed class OutboxDispatchOptions
{
    /// <summary>Configuration section path.</summary>
    public const string SectionName = "Cohesio:Outbox";

    /// <summary>Gets or sets the maximum number of messages claimed per poll iteration.</summary>
    public int BatchSize { get; set; } = 20;

    /// <summary>Gets or sets the delay in seconds between background polling cycles.</summary>
    public int PollIntervalSeconds { get; set; } = 5;

    /// <summary>Gets or sets the lease duration in seconds held by a worker while dispatching a message.</summary>
    public int LeaseDurationSeconds { get; set; } = 60;

    /// <summary>Gets or sets the maximum dispatch attempts before moving a message to <see cref="OutboxMessageStatus.DeadLettered"/>.</summary>
    public int MaxAttempts { get; set; } = 5;

    /// <summary>Gets or sets the base exponential backoff delay in seconds between retries.</summary>
    public int BaseRetryDelaySeconds { get; set; } = 5;
}
