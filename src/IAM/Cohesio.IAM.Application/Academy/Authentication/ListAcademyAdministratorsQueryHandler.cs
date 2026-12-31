using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Abstractions.Modules;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.BuildingBlocks.Domain.Enums;
using Cohesio.IAM.Application.Academy.Errors;

namespace Cohesio.IAM.Application.Academy.Authentication;

/// <summary>
/// Handles <see cref="ListAcademyAdministratorsQuery"/> for owning Tenant administrators
/// and Platform governance operators, verifying Academy ownership before querying.
/// </summary>
public sealed class ListAcademyAdministratorsQueryHandler(
    ICurrentActor currentActor,
    IAcademyAuthenticationService authenticationService,
    IAcademyTenantLookup? academyTenantLookup = null)
    : IQueryHandler<ListAcademyAdministratorsQuery, IReadOnlyList<AcademyAdministratorDto>>
{
    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<AcademyAdministratorDto>>> Handle(
        ListAcademyAdministratorsQuery request,
        CancellationToken cancellationToken)
    {
        var actor = currentActor.Actor;
        if (actor is null)
            return Result.Failure<IReadOnlyList<AcademyAdministratorDto>>(AcademyIamErrors.ActorRequired());

        var isPlatform = actor.IdentityContext == IdentityContext.Platform;
        var isTenant = actor.IdentityContext == IdentityContext.Tenant && actor.ContextId.HasValue && actor.ContextId.Value != Guid.Empty;
        if (!isPlatform && !isTenant)
            return Result.Failure<IReadOnlyList<AcademyAdministratorDto>>(AcademyIamErrors.InvalidActorContext("Only owning Tenant or Platform actors can list Academy Administrators."));

        if (academyTenantLookup is not null)
        {
            var ownerTenantId = await academyTenantLookup.GetTenantIdForAcademyAsync(request.AcademyId, cancellationToken);
            if (!ownerTenantId.HasValue)
                return Result.Failure<IReadOnlyList<AcademyAdministratorDto>>(AcademyIamErrors.AcademyNotFound(request.AcademyId));

            if (isTenant && ownerTenantId.Value != actor.ContextId!.Value)
                return Result.Failure<IReadOnlyList<AcademyAdministratorDto>>(AcademyIamErrors.OwnershipViolation("The target Academy does not belong to your Tenant."));
        }

        return await authenticationService.ListAdministratorsAsync(request.AcademyId, cancellationToken);
    }
}
