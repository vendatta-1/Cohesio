using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.IAM.Application.Authentication;

namespace Cohesio.IAM.Application.Tenant.Authentication;

/// <summary>
/// Handles <see cref="ConfirmTenantMfaEnrollmentCommand"/> for the authenticated Tenant Account.
/// </summary>
public sealed class ConfirmTenantMfaEnrollmentCommandHandler(
    ICurrentActor currentActor,
    ITenantAuthenticationService authenticationService)
    : ICommandHandler<ConfirmTenantMfaEnrollmentCommand, MfaRecoveryCodesDto>
{
    /// <summary>Confirms TOTP MFA enrollment and returns single-display recovery codes.</summary>
    public Task<Result<MfaRecoveryCodesDto>> Handle(
        ConfirmTenantMfaEnrollmentCommand request,
        CancellationToken cancellationToken)
    {
        var actorResult = TenantActorGuard.RequireTenantActor(currentActor);
        if (actorResult.IsFailure)
            return Task.FromResult(Result.Failure<MfaRecoveryCodesDto>(actorResult.Error));

        return authenticationService.ConfirmMfaEnrollmentAsync(
            actorResult.Value.ActorId,
            request.VerificationCode,
            cancellationToken);
    }
}
