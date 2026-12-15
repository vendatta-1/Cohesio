using Cohesio.BuildingBlocks.Application.Abstractions.Idempotency;
using Cohesio.BuildingBlocks.Application.Abstractions.Time;

namespace Cohesio.BuildingBlocks.Application.Tests.Abstractions.Idempotency;

public sealed class IdempotencyAcquisitionResultTests
{
    [Fact]
    public void Factories_ShouldPreserveStatusAndRecord()
    {
        var record = new IdempotencyRecord(
            "key",
            IdempotencyScope.Platform,
            null,
            "CreateOrder",
            "request-hash",
            IdempotencyHashAlgorithm.SHA256,
            new FixedClock());

        AssertFactory(IdempotencyAcquisitionResult.Acquired(record), IdempotencyAcquisitionStatus.Acquired, record);
        AssertFactory(IdempotencyAcquisitionResult.AlreadyCompleted(record), IdempotencyAcquisitionStatus.AlreadyCompleted, record);
        AssertFactory(IdempotencyAcquisitionResult.AlreadyProcessing(record), IdempotencyAcquisitionStatus.AlreadyProcessing, record);
        AssertFactory(IdempotencyAcquisitionResult.Conflict(record), IdempotencyAcquisitionStatus.Conflict, record);
        AssertFactory(IdempotencyAcquisitionResult.Failed(record), IdempotencyAcquisitionStatus.Failed, record);
    }

    [Theory]
    [InlineData(IdempotencyAcquisitionStatus.Acquired)]
    [InlineData(IdempotencyAcquisitionStatus.AlreadyCompleted)]
    [InlineData(IdempotencyAcquisitionStatus.AlreadyProcessing)]
    [InlineData(IdempotencyAcquisitionStatus.Conflict)]
    [InlineData(IdempotencyAcquisitionStatus.Failed)]
    public void Factories_ShouldRejectNullRecordForEveryStatus(
        IdempotencyAcquisitionStatus status)
    {
        Func<IdempotencyAcquisitionResult> createResult = status switch
        {
            IdempotencyAcquisitionStatus.Acquired => () => IdempotencyAcquisitionResult.Acquired(null!),
            IdempotencyAcquisitionStatus.AlreadyCompleted => () => IdempotencyAcquisitionResult.AlreadyCompleted(null!),
            IdempotencyAcquisitionStatus.AlreadyProcessing => () => IdempotencyAcquisitionResult.AlreadyProcessing(null!),
            IdempotencyAcquisitionStatus.Conflict => () => IdempotencyAcquisitionResult.Conflict(null!),
            IdempotencyAcquisitionStatus.Failed => () => IdempotencyAcquisitionResult.Failed(null!),
            _ => throw new ArgumentOutOfRangeException(nameof(status))
        };

        Assert.Throws<ArgumentNullException>(
            () => createResult());
    }

    private static void AssertFactory(
        IdempotencyAcquisitionResult result,
        IdempotencyAcquisitionStatus expectedStatus,
        IdempotencyRecord expectedRecord)
    {
        Assert.Equal(expectedStatus, result.Status);
        Assert.Same(expectedRecord, result.Record);
    }

    private sealed class FixedClock : IClock
    {
        public DateTimeOffset UtcNow { get; } = DateTimeOffset.UtcNow;
    }
}