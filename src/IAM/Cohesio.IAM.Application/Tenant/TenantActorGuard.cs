using System;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.BuildingBlocks.Domain.Enums;
using Cohesio.BuildingBlocks.Domain.Identifiers;
using Cohesio.IAM.Application.Tenant.Errors;

namespace Cohesio.IAM.Application.Tenant;

internal static class TenantActorGuard
{
    public static Result<ActorReference> RequireControlPlaneActor(ICurrentActor currentActor, Guid? targetTenantId = null)
    {
        var actor = currentActor.Actor;
        if (actor is null)
            return Result.Failure<ActorReference>(TenantIamErrors.ActorRequired());

        if (actor.IdentityContext == IdentityContext.Academy)
            return Result.Failure<ActorReference>(TenantIamErrors.InvalidActorContext("Academy actors cannot operate on Tenant IAM."));

        if (targetTenantId.HasValue &&
            actor.IdentityContext == IdentityContext.Tenant &&
            actor.ContextId != targetTenantId.Value)
        {
            return Result.Failure<ActorReference>(TenantIamErrors.InvalidActorContext("A Tenant actor cannot operate on another Tenant."));
        }

        return Result.Success(actor);
    }

    /// <summary>
    /// Validates that the current caller is strictly authenticated under <see cref="IdentityContext.Tenant"/>
    /// for self-service Tenant account operations (such as <c>/me</c>, password change, MFA management, and session sign-out).
    /// </summary>
    public static Result<ActorReference> RequireTenantActor(ICurrentActor currentActor)
    {
        var actor = currentActor.Actor;
        if (actor is null)
            return Result.Failure<ActorReference>(TenantIamErrors.ActorRequired());

        if (actor.IdentityContext != IdentityContext.Tenant)
            return Result.Failure<ActorReference>(TenantIamErrors.InvalidActorContext("This operation requires a Tenant-context actor."));

        return Result.Success(actor);
    }
}
