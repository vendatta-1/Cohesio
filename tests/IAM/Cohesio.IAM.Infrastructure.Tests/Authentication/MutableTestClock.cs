using System;
using Cohesio.BuildingBlocks.Application.Abstractions.Time;

namespace Cohesio.IAM.Infrastructure.Tests.Authentication;

/// <summary>
/// Deterministic mutable <see cref="IClock"/> implementation for authentication expiration tests.
/// </summary>
internal sealed class MutableTestClock(DateTimeOffset initialUtcNow) : IClock
{
    /// <inheritdoc />
    public DateTimeOffset UtcNow { get; private set; } = initialUtcNow.ToUniversalTime();

    /// <summary>Advances the clock forward by <paramref name="delta"/>.</summary>
    public void Advance(TimeSpan delta) => UtcNow = UtcNow.Add(delta);
}
