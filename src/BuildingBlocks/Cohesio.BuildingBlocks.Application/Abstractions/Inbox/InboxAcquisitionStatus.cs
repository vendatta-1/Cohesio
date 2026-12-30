namespace Cohesio.BuildingBlocks.Application.Abstractions.Inbox;

/// <summary>
/// Result of attempting to register an incoming integration message in a module's Inbox.
/// </summary>
public enum InboxAcquisitionStatus
{
    /// <summary>The message was newly registered and the consumer should execute its handler.</summary>
    Acquired = 0,

    /// <summary>The message was already processed previously; the consumer must acknowledge without repeating side effects.</summary>
    AlreadyProcessed = 1,

    /// <summary>Another consumer instance currently holds the message in progress.</summary>
    AlreadyProcessing = 2
}
