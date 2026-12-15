using Cohesio.BuildingBlocks.Application.Abstractions.Idempotency;
using Cohesio.BuildingBlocks.Application.Abstractions.Time;

namespace Cohesio.BuildingBlocks.Application.Tests.Abstractions.Idempotency;

public sealed class IdempotencyRecordTests
{
    private static readonly DateTimeOffset Now =
        new(2026, 1, 2, 3, 4, 5, TimeSpan.Zero);

    [Fact]
    public void Constructor_ShouldStartProcessingAtClockTime()
    {
        var record = CreateRecord();

        Assert.NotEqual(Guid.Empty, record.Id);
        Assert.Equal(IdempotencyStatus.Processing, record.Status);
        Assert.Equal(Now, record.CreatedAtUtc);
        Assert.Null(record.Response);
        Assert.Null(record.CompletedAtUtc);
        Assert.Null(record.ExpiresAtUtc);
        Assert.Null(record.FailureCode);
    }

    [Fact]
    public void Constructor_ShouldRejectTenantScopeWithoutScopeId()
    {
        Assert.Throws<ArgumentException>(() => new IdempotencyRecord(
            "key",
            IdempotencyScope.Tenant,
            null,
            "CreateOrder",
            "request-hash",
            IdempotencyHashAlgorithm.SHA256,
            new FixedClock(Now)));
    }

    [Fact]
    public void Constructor_ShouldRejectUndefinedHashAlgorithm()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new IdempotencyRecord(
            "key",
            IdempotencyScope.Platform,
            null,
            "CreateOrder",
            "request-hash",
            (IdempotencyHashAlgorithm)int.MaxValue,
            new FixedClock(Now)));
    }

    [Fact]
    public void Complete_ShouldStoreResponseAndCompletionMetadata()
    {
        var record = CreateRecord();
        var clock = new FixedClock(Now.AddMinutes(1));
        var expiresAt = Now.AddHours(1);

        record.Complete("serialized-response", expiresAt, clock);

        Assert.Equal(IdempotencyStatus.Completed, record.Status);
        Assert.Equal("serialized-response", record.Response);
        Assert.Equal(clock.UtcNow, record.CompletedAtUtc);
        Assert.Equal(expiresAt, record.ExpiresAtUtc);
        Assert.Null(record.FailureCode);
    }

    [Fact]
    public void Fail_ShouldRecordFailureAndPreventFurtherTransitions()
    {
        var record = CreateRecord();

        record.Fail("Order.Invalid", new FixedClock(Now.AddMinutes(1)));

        Assert.Equal(IdempotencyStatus.Failed, record.Status);
        Assert.Equal("Order.Invalid", record.FailureCode);
        Assert.Null(record.Response);
        Assert.Null(record.CompletedAtUtc);
        Assert.Null(record.ExpiresAtUtc);
        Assert.Throws<InvalidOperationException>(
            () => record.Complete("response", Now.AddHours(1), new FixedClock(Now)));
        Assert.Throws<InvalidOperationException>(
            () => record.Fail("Order.Invalid", new FixedClock(Now)));
    }

    [Fact]
    public void Complete_ShouldRejectExpirationAtOrBeforeCompletionTime()
    {
        var record = CreateRecord();
        var clock = new FixedClock(Now.AddMinutes(1));

        Assert.Throws<ArgumentOutOfRangeException>(
            () => record.Complete("response", clock.UtcNow, clock));
        Assert.Equal(IdempotencyStatus.Processing, record.Status);
    }

    [Fact]
    public void Complete_ShouldRejectRepeatedTransition()
    {
        var record = CreateRecord();
        record.Complete("response", Now.AddHours(1), new FixedClock(Now));

        Assert.Throws<InvalidOperationException>(
            () => record.Complete("other-response", Now.AddHours(2), new FixedClock(Now)));
        Assert.Throws<InvalidOperationException>(
            () => record.Fail("Order.Invalid", new FixedClock(Now)));

        Assert.Equal(IdempotencyStatus.Completed, record.Status);
        Assert.Equal("response", record.Response);
    }

    private static IdempotencyRecord CreateRecord(IClock? clock = null)
        => new(
            "key",
            IdempotencyScope.Platform,
            null,
            "CreateOrder",
            "request-hash",
            IdempotencyHashAlgorithm.SHA256,
            clock ?? new FixedClock(Now));

    private sealed class FixedClock(DateTimeOffset utcNow) : IClock
    {
        public DateTimeOffset UtcNow { get; } = utcNow;
    }
}