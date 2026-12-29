using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.IAM.Application.Tenant;

namespace Cohesio.IAM.Application.Tenant.Authentication;

/// <summary>
/// Handles <see cref="DisableTenantMfaCommand"/> for the authenticated Tenant Account.
/// </summary>
public sealed class DisableTenantMfaCommandHandler(
    ICurrentActor currentActor,
    ITenantAuthenticationService authenticationService)
    : ICommandHandler<DisableTenantMfaCommand>
{
    /// <summary>Disables TOTP MFA for the authenticated Tenant Account.</summary>
    public Task<Result> Handle(
        DisableTenantMfaCommand request,
        CancellationToken cancellationToken)
    {
        var actorResult = TenantActorGuard.RequireTenantActor(currentActor);
        if (actorResult.IsFailure)
            return Task.FromResult(Result.Failure(actorResult.Error));

        return authenticationService.DisableMfaAsync(
            actorResult.Value.ActorId,
            request.CurrentPassword,
            request.VerificationCode,
            request.IsRecoveryCode,
            cancellationToken);
    }
}
