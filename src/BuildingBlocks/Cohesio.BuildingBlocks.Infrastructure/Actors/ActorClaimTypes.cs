namespace Cohesio.BuildingBlocks.Infrastructure.Actors;

/// <summary>
/// Defines the claim names used to construct the current actor's identity and context.
/// </summary>
public static class ActorClaimTypes
{
    /// <summary>The claim type containing the actor's unique identifier.</summary>
    public const string ActorId = "cohesio:actor_id";

    /// <summary>The claim type containing the actor's <see cref="Cohesio.BuildingBlocks.Domain.Enums.ActorType"/>.</summary>
    public const string ActorType = "cohesio:actor_type";

    /// <summary>The claim type containing the actor's <see cref="Cohesio.BuildingBlocks.Domain.Enums.IdentityContext"/>.</summary>
    public const string IdentityContext = "cohesio:identity_context";

    /// <summary>The optional claim type containing the identifier of the actor's tenant or academy context.</summary>
    public const string ContextId = "cohesio:context_id";
}