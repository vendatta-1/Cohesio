using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.IAM.Application.Academy;
using Cohesio.IAM.Application.Authentication;

namespace Cohesio.IAM.Application.Academy.Authentication;

/// <summary>
/// Handles <see cref="ConfirmAcademyMfaEnrollmentCommand"/> for the authenticated Academy account.
/// </summary>
public sealed class ConfirmAcademyMfaEnrollmentCommandHandler(
    ICurrentActor currentActor,
    IAcademyAuthenticationService authenticationService)
    : ICommandHandler<ConfirmAcademyMfaEnrollmentCommand, MfaRecoveryCodesDto>
{
    /// <summary>Confirms TOTP MFA enrollment and returns single-display recovery codes.</summary>
    public Task<Result<MfaRecoveryCodesDto>> Handle(
        ConfirmAcademyMfaEnrollmentCommand request,
        CancellationToken cancellationToken)
    {
        var actorResult = AcademyActorGuard.RequireAcademyActor(currentActor, request.AcademyId);
        if (actorResult.IsFailure)
            return Task.FromResult(Result.Failure<MfaRecoveryCodesDto>(actorResult.Error));

        return authenticationService.ConfirmMfaEnrollmentAsync(
            request.AcademyId,
            actorResult.Value.ActorId,
            request.VerificationCode,
            cancellationToken);
    }
}
