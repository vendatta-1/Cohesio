using System;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.BuildingBlocks.Domain.Enums;
using Cohesio.BuildingBlocks.Domain.Identifiers;
using Cohesio.IAM.Application.Academy.Errors;

namespace Cohesio.IAM.Application.Academy;

/// <summary>
/// Enforces that Academy IAM operations execute strictly under a resolved <see cref="IdentityContext.Academy"/> actor
/// matching the target Academy boundary (ADR-0021).
/// </summary>
internal static class AcademyActorGuard
{
    /// <summary>Validates that the current actor belongs to <paramref name="academyId"/> within the Academy context.</summary>
    public static Result<ActorReference> RequireAcademyActor(ICurrentActor currentActor, Guid academyId)
    {
        var actor = currentActor.Actor;
        if (actor is null)
            return Result.Failure<ActorReference>(AcademyIamErrors.ActorRequired());

        if (actor.IdentityContext != IdentityContext.Academy)
            return Result.Failure<ActorReference>(AcademyIamErrors.InvalidActorContext("This operation requires an Academy-context actor."));

        if (academyId == Guid.Empty || actor.ContextId != academyId)
            return Result.Failure<ActorReference>(AcademyIamErrors.InvalidActorContext("Actor does not belong to the target Academy context."));

        return Result.Success(actor);
    }
}
