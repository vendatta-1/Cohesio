using System;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.BuildingBlocks.Domain.Enums;
using Cohesio.IAM.Application.Tenant.Errors;

namespace Cohesio.IAM.Application.Tenant.Authentication;

/// <summary>
/// Handles <see cref="BootstrapTenantAdministratorCommand"/> for Platform governance operators.
/// </summary>
public sealed class BootstrapTenantAdministratorCommandHandler(
    ICurrentActor currentActor,
    ITenantAuthenticationService authenticationService)
    : ICommandHandler<BootstrapTenantAdministratorCommand, Guid>
{
    /// <inheritdoc />
    public Task<Result<Guid>> Handle(
        BootstrapTenantAdministratorCommand request,
        CancellationToken cancellationToken)
    {
        var actor = currentActor.Actor;
        if (actor is null)
            return Task.FromResult(Result.Failure<Guid>(TenantIamErrors.ActorRequired()));

        if (actor.IdentityContext != IdentityContext.Platform)
            return Task.FromResult(Result.Failure<Guid>(TenantIamErrors.InvalidActorContext("Only Platform governance operators can bootstrap a Tenant Administrator.")));

        return authenticationService.BootstrapAdministratorAsync(
            request.TenantId,
            request.Email,
            request.DisplayName,
            request.InitialPassword,
            request.ActivateImmediately,
            actor,
            request.RequireEmailConfirmation,
            cancellationToken);
    }
}
