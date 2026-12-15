namespace Cohesio.BuildingBlocks.Application.Behaviors;

/// <summary>
/// Defines duration thresholds used by the performance pipeline behaviors.
/// </summary>
public sealed class PerformanceOptions
{
    /// <summary>
    /// Gets the configuration section name for these options.
    /// </summary>
    public const string SectionName = "Performance";

    /// <summary>
    /// Gets or sets the fallback threshold, in milliseconds, for requests without a more specific threshold.
    /// </summary>
    public int DefaultThresholdMilliseconds { get; set; } = 500;

    /// <summary>
    /// Gets or sets the threshold, in milliseconds, for query requests.
    /// </summary>
    public int QueryThresholdMilliseconds { get; set; } = 500;

    /// <summary>
    /// Gets or sets the threshold, in milliseconds, for command requests.
    /// </summary>
    public int CommandThresholdMilliseconds { get; set; } = 1000;

    /// <summary>
    /// Gets or sets request-specific thresholds in milliseconds, keyed by fully qualified request type name.
    /// </summary>
    public Dictionary<string, int> RequestThresholds { get; set; } = new();
}