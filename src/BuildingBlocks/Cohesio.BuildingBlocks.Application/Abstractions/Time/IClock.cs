namespace Cohesio.BuildingBlocks.Application.Abstractions.Time;

/// <summary>
/// Provides the current UTC time.
/// </summary>
public interface IClock
{
    /// <summary>
    /// Gets the current time in UTC.
    /// </summary>
    DateTimeOffset UtcNow { get; }
}