using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.IAM.Application.Authentication;
using Cohesio.IAM.Application.Platform;

namespace Cohesio.IAM.Application.Platform.Authentication;

/// <summary>
/// Handles <see cref="ConfirmPlatformMfaEnrollmentCommand"/> by verifying the TOTP code, enabling MFA,
/// and generating single-display recovery codes.
/// </summary>
public sealed class ConfirmPlatformMfaEnrollmentCommandHandler(
    ICurrentActor currentActor,
    IPlatformAuthenticationService authenticationService)
    : ICommandHandler<ConfirmPlatformMfaEnrollmentCommand, MfaRecoveryCodesDto>
{
    /// <summary>Confirms TOTP MFA enrollment for the authenticated Platform Operator.</summary>
    public Task<Result<MfaRecoveryCodesDto>> Handle(
        ConfirmPlatformMfaEnrollmentCommand request,
        CancellationToken cancellationToken)
    {
        var actorResult = PlatformActorGuard.RequirePlatformActor(currentActor);
        if (actorResult.IsFailure)
            return Task.FromResult(Result.Failure<MfaRecoveryCodesDto>(actorResult.Error));

        return authenticationService.ConfirmMfaEnrollmentAsync(
            actorResult.Value.ActorId,
            request.VerificationCode,
            cancellationToken);
    }
}
