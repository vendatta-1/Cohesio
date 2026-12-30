namespace Cohesio.BuildingBlocks.Application.Abstractions.Inbox;

/// <summary>
/// Processing lifecycle status of a module-owned Inbox deduplication record.
/// </summary>
public enum InboxMessageStatus
{
    /// <summary>Message has been received and claimed for local transactional processing.</summary>
    Received = 0,

    /// <summary>Message has been processed successfully and committed atomically with business state.</summary>
    Processed = 1,

    /// <summary>Message processing failed and is recorded for diagnostics or controlled retry.</summary>
    Failed = 2
}
