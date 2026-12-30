using System;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.IAM.Application.Tenant;

namespace Cohesio.IAM.Application.Tenant.Authentication;

/// <summary>
/// Handles <see cref="ProvisionTenantAccountCommand"/> for authorized Control Plane actors.
/// </summary>
public sealed class ProvisionTenantAccountCommandHandler(
    ICurrentActor currentActor,
    ITenantAuthenticationService authenticationService)
    : ICommandHandler<ProvisionTenantAccountCommand, Guid>
{
    /// <summary>Provisions a Tenant Account with isolated Identity credentials and optional initial membership.</summary>
    public Task<Result<Guid>> Handle(
        ProvisionTenantAccountCommand request,
        CancellationToken cancellationToken)
    {
        var actorResult = TenantActorGuard.RequireControlPlaneActor(currentActor, request.InitialTenantId);
        if (actorResult.IsFailure)
            return Task.FromResult(Result.Failure<Guid>(actorResult.Error));

        return authenticationService.ProvisionAccountAsync(
            request.Email,
            request.DisplayName,
            request.InitialPassword,
            request.InitialTenantId,
            request.ActivateImmediately,
            actorResult.Value,
            request.RequireEmailConfirmation,
            cancellationToken);
    }
}
