namespace Cohesio.BuildingBlocks.Application.Abstractions.Outbox;

/// <summary>
/// Lifecycle status of a module-owned Outbox message as defined in the Cohesio Outbox &amp; Inbox Standard.
/// </summary>
public enum OutboxMessageStatus
{
    /// <summary>Waiting to be claimed by a dispatcher worker.</summary>
    Pending = 0,

    /// <summary>Actively leased by a dispatcher worker outside an open database transaction.</summary>
    Processing = 1,

    /// <summary>Successfully published or processed by its target handler/transport.</summary>
    Dispatched = 2,

    /// <summary>Exhausted retry attempts or hit a permanent failure; preserved for inspection and replay.</summary>
    DeadLettered = 3
}
