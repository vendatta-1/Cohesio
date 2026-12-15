namespace Cohesio.BuildingBlocks.Application.Abstractions.Idempotency;

public enum IdempotencyAcquisitionStatus
{
    Acquired = 0,
    AlreadyCompleted = 1,
    AlreadyProcessing = 2,
    Conflict = 3,
    Failed = 4
}