namespace Cohesio.BuildingBlocks.Application.Abstractions.IntegrationEvents;

/// <summary>
/// Represents an event intended to be communicated outside the originating application boundary.
/// </summary>
public interface IIntegrationEvent
{
    /// <summary>Gets the unique identifier of this integration event.</summary>
    Guid EventId { get; }

    /// <summary>Gets the UTC time at which this event occurred.</summary>
    DateTimeOffset OccurredAtUtc { get; }
}