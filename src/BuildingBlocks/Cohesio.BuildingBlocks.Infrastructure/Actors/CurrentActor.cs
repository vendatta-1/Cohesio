using System.Security.Claims;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Domain.Enums;
using Cohesio.BuildingBlocks.Domain.Identifiers;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace Cohesio.BuildingBlocks.Infrastructure.Actors;

/// <summary>
/// Resolves the current actor from an explicit execution scope first, falling back to authenticated HTTP request claims.
/// </summary>
public sealed class CurrentActor(
    ILogger<CurrentActor> logger,
    IHttpContextAccessor httpContextAccessor,
    IActorContextAccessor actorContextAccessor) : ICurrentActor
{
    public ActorReference? Actor
    {
        get
        {
            if (actorContextAccessor.Actor is { } scopedActor)
                return scopedActor;

            var principal = httpContextAccessor.HttpContext?.User;

            if (principal?.Identity?.IsAuthenticated != true)
                return null;

            return TryGetActor(principal);
        }
    }

    private ActorReference? TryGetActor(ClaimsPrincipal principal)
    {
        var actorIdClaim = principal.FindFirst(ActorClaimTypes.ActorId)?.Value;
        var actorTypeClaim = principal.FindFirst(ActorClaimTypes.ActorType)?.Value;
        var identityContextClaim = principal.FindFirst(ActorClaimTypes.IdentityContext)?.Value;
        var contextIdClaim = principal.FindFirst(ActorClaimTypes.ContextId)?.Value;

        if (!Guid.TryParse(actorIdClaim, out var actorId))
            return LogInvalidClaim(ActorClaimTypes.ActorId);

        if (!Enum.TryParse<ActorType>(actorTypeClaim, true, out var actorType) ||
            !Enum.IsDefined(actorType))
            return LogInvalidClaim(ActorClaimTypes.ActorType);

        if (!Enum.TryParse<IdentityContext>(identityContextClaim, true, out var identityContext) ||
            !Enum.IsDefined(identityContext))
            return LogInvalidClaim(ActorClaimTypes.IdentityContext);

        Guid? contextId = null;

        if (!string.IsNullOrWhiteSpace(contextIdClaim))
        {
            if (!Guid.TryParse(contextIdClaim, out var parsedContextId))
                return LogInvalidClaim(ActorClaimTypes.ContextId);

            contextId = parsedContextId;
        }

        try
        {
            return new ActorReference(
                actorId,
                actorType,
                identityContext,
                contextId);
        }
        catch (ArgumentException exception)
        {
            logger.LogWarning(
                exception,
                "Failed to resolve current actor because the actor context is invalid.");

            return null;
        }
    }

    private ActorReference? LogInvalidClaim(string claimType)
    {
        logger.LogWarning(
            "Failed to resolve current actor. Claim {ClaimType} is missing or invalid.",
            claimType);

        return null;
    }
}
