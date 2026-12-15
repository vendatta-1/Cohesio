using Cohesio.BuildingBlocks.Domain.Enums;

namespace Cohesio.BuildingBlocks.Domain.Identifiers;

/// <summary>
/// Represents a reference to an actor within the system, encapsulating the actor's identity and context.
/// </summary>
public sealed record ActorReference
{
    public ActorReference(
        Guid actorId,
        ActorType actorType,
        IdentityContext identityContext,
        Guid? contextId = null)
    {
        if (actorId == Guid.Empty)
            throw new ArgumentException("ActorId cannot be empty.", nameof(actorId));
        if (!Enum.IsDefined(actorType))
            throw new ArgumentException("Invalid ActorType.", nameof(actorType));
        if (!Enum.IsDefined(identityContext))
            throw new ArgumentException("Invalid IdentityContext.", nameof(identityContext));
        if (identityContext == IdentityContext.Platform && contextId.HasValue)
            throw new ArgumentException("ContextId must be null for Platform context.", nameof(contextId));

        if (identityContext != IdentityContext.Platform &&
            (!contextId.HasValue || contextId == Guid.Empty))
            throw new ArgumentException(
                "Tenant and Academy actors require a valid context ID.",
                nameof(contextId));
        ActorId = actorId;
        ActorType = actorType;
        IdentityContext = identityContext;
        ContextId = contextId;
    }

    public Guid ActorId { get; }
    public ActorType ActorType { get; }
    public IdentityContext IdentityContext { get; }
    public Guid? ContextId { get; }
}