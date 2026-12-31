using System;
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
/// Handles <see cref="BootstrapAcademyAdministratorCommand"/> for owning Tenant administrators
/// and Platform governance operators, verifying Academy ownership before provisioning.
/// </summary>
public sealed class BootstrapAcademyAdministratorCommandHandler(
    ICurrentActor currentActor,
    IAcademyAuthenticationService authenticationService,
    IAcademyTenantLookup? academyTenantLookup = null)
    : ICommandHandler<BootstrapAcademyAdministratorCommand, Guid>
{
    /// <inheritdoc />
    public async Task<Result<Guid>> Handle(
        BootstrapAcademyAdministratorCommand request,
        CancellationToken cancellationToken)
    {
        var actor = currentActor.Actor;
        if (actor is null)
            return Result.Failure<Guid>(AcademyIamErrors.ActorRequired());

        var isPlatform = actor.IdentityContext == IdentityContext.Platform;
        var isTenant = actor.IdentityContext == IdentityContext.Tenant && actor.ContextId.HasValue && actor.ContextId.Value != Guid.Empty;
        if (!isPlatform && !isTenant)
            return Result.Failure<Guid>(AcademyIamErrors.InvalidActorContext("Only owning Tenant or Platform actors can bootstrap an Academy Administrator."));

        if (academyTenantLookup is not null)
        {
            var ownerTenantId = await academyTenantLookup.GetTenantIdForAcademyAsync(request.AcademyId, cancellationToken);
            if (!ownerTenantId.HasValue)
                return Result.Failure<Guid>(AcademyIamErrors.AcademyNotFound(request.AcademyId));

            if (isTenant && ownerTenantId.Value != actor.ContextId!.Value)
                return Result.Failure<Guid>(AcademyIamErrors.OwnershipViolation("The target Academy does not belong to your Tenant."));
        }

        return await authenticationService.BootstrapAdministratorAsync(
            request.AcademyId,
            request.Email,
            request.DisplayName,
            request.InitialPassword,
            request.ActivateImmediately,
            actor,
            request.RequireEmailConfirmation,
            cancellationToken);
    }
}
