namespace Cohesio.BuildingBlocks.Application.Abstractions.Idempotency;

public sealed record IdempotencyAcquisitionResult
{
    public IdempotencyAcquisitionStatus Status { get; }

    public IdempotencyRecord Record { get; }

    private IdempotencyAcquisitionResult(
        IdempotencyAcquisitionStatus status,
        IdempotencyRecord record)
    {
        if (!Enum.IsDefined(status))
            throw new ArgumentOutOfRangeException(nameof(status));

        ArgumentNullException.ThrowIfNull(record);

        Status = status;
        Record = record;
    }

    public static IdempotencyAcquisitionResult Acquired(
        IdempotencyRecord record)
        => new(IdempotencyAcquisitionStatus.Acquired, record);

    public static IdempotencyAcquisitionResult AlreadyCompleted(
        IdempotencyRecord record)
        => new(IdempotencyAcquisitionStatus.AlreadyCompleted, record);

    public static IdempotencyAcquisitionResult AlreadyProcessing(
        IdempotencyRecord record)
        => new(IdempotencyAcquisitionStatus.AlreadyProcessing, record);

    public static IdempotencyAcquisitionResult Conflict(
        IdempotencyRecord record)
        => new(IdempotencyAcquisitionStatus.Conflict, record);

    public static IdempotencyAcquisitionResult Failed(
        IdempotencyRecord record)
        => new(IdempotencyAcquisitionStatus.Failed, record);
}