using Cohesio.BuildingBlocks.Domain.Identifiers;

namespace Cohesio.BuildingBlocks.Infrastructure.Actors;

/// <summary>
/// Provides access to, and scoped replacement of, the actor associated with the current execution flow.
/// </summary>
public interface IActorContextAccessor
{
    /// <summary>Gets the actor currently associated with the execution flow, if any.</summary>
    public ActorReference? Actor { get;  }

    /// <summary>Temporarily associates an actor with the current execution flow.</summary>
    /// <param name="actor">The actor to associate with the scope.</param>
    /// <returns>A disposable scope that restores the previous actor when disposed.</returns>
    IDisposable BeginScope(ActorReference actor);
}