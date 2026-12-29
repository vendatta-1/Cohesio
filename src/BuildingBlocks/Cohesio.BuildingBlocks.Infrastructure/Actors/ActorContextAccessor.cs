using Cohesio.BuildingBlocks.Domain.Identifiers;

namespace Cohesio.BuildingBlocks.Infrastructure.Actors;

/// <summary>
/// Stores the actor associated with the current asynchronous execution flow.
/// </summary>
public sealed class ActorContextAccessor :IActorContextAccessor
{
    private static readonly AsyncLocal<ActorReference?> CurrentActor = new();

    /// <summary>
    /// Gets or sets the actor currently associated with the asynchronous execution flow.
    /// </summary>
    public ActorReference? Actor
    {
        get => CurrentActor.Value;
        set => CurrentActor.Value = value;
    }

    /// <summary>
    /// Temporarily associates an actor with the current execution flow.
    /// </summary>
    /// <param name="actor">The actor to associate with the scope.</param>
    /// <returns>A scope that restores the previously associated actor when disposed.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="actor"/> is <see langword="null"/>.</exception>
    public IDisposable BeginScope(ActorReference actor)
    {
        ArgumentNullException.ThrowIfNull(actor);
        var prevActor = CurrentActor.Value;
        CurrentActor.Value = actor;
        return new ActorContextScope(CurrentActor, prevActor);
    }

    /// <summary>Restores the previously associated actor when the temporary context scope ends.</summary>
    private sealed record ActorContextScope(AsyncLocal<ActorReference?> currentActor, ActorReference? prevActor):IDisposable
    {
        private bool _disposed;
        
        /// <summary>Restores the previous actor if this scope has not already been disposed.</summary>
        public void Dispose()
        {
          if(_disposed)
              return;
          currentActor.Value = prevActor;
          _disposed = true;
        }
    }
}