using Cohesio.BuildingBlocks.Application.Abstractions.Time;

namespace Cohesio.BuildingBlocks.Infrastructure.Time;

/// <summary>
/// Supplies the current UTC time from the system clock.
/// </summary>
public sealed class SystemClock:IClock
{
    /// <summary>Gets the current system time in UTC.</summary>
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}