using Cohesio.BuildingBlocks.Domain.Identifiers;

namespace Cohesio.BuildingBlocks.Application.Abstractions.Actors;

/// <summary>
/// Provides access to the actor associated with the current operation.
/// </summary>
public interface ICurrentActor
{
    /// <summary>
    /// Gets the current actor, or <see langword="null"/> when no actor is associated with the operation.
    /// </summary>
    ActorReference? Actor { get; }
}