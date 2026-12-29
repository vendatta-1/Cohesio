using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.IAM.Application.Academy;

namespace Cohesio.IAM.Application.Academy.Authentication;

/// <summary>
/// Handles <see cref="DisableAcademyMfaCommand"/> for the authenticated Academy account.
/// </summary>
public sealed class DisableAcademyMfaCommandHandler(
    ICurrentActor currentActor,
    IAcademyAuthenticationService authenticationService)
    : ICommandHandler<DisableAcademyMfaCommand>
{
    /// <summary>Disables TOTP MFA for the authenticated Academy account.</summary>
    public Task<Result> Handle(
        DisableAcademyMfaCommand request,
        CancellationToken cancellationToken)
    {
        var actorResult = AcademyActorGuard.RequireAcademyActor(currentActor, request.AcademyId);
        if (actorResult.IsFailure)
            return Task.FromResult(Result.Failure(actorResult.Error));

        return authenticationService.DisableMfaAsync(
            request.AcademyId,
            actorResult.Value.ActorId,
            request.CurrentPassword,
            request.VerificationCode,
            request.IsRecoveryCode,
            cancellationToken);
    }
}
