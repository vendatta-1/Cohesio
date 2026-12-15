namespace Cohesio.BuildingBlocks.Application.Behaviors;

public sealed class PerformanceOptions
{
    public const string SectionName = "Performance";

    public int DefaultThresholdMilliseconds { get; set; } = 500;

    public int QueryThresholdMilliseconds { get; set; } = 500;

    public int CommandThresholdMilliseconds { get; set; } = 1000;

    public Dictionary<string, int> RequestThresholds { get; set; } = new();
}