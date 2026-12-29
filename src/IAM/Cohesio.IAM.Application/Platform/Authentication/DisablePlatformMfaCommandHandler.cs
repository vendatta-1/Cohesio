using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.IAM.Application.Platform;

namespace Cohesio.IAM.Application.Platform.Authentication;

/// <summary>
/// Handles <see cref="DisablePlatformMfaCommand"/> for the authenticated Platform Operator.
/// </summary>
public sealed class DisablePlatformMfaCommandHandler(
    ICurrentActor currentActor,
    IPlatformAuthenticationService authenticationService)
    : ICommandHandler<DisablePlatformMfaCommand>
{
    /// <summary>Disables MFA after verifying current password and second-factor proof.</summary>
    public Task<Result> Handle(
        DisablePlatformMfaCommand request,
        CancellationToken cancellationToken)
    {
        var actorResult = PlatformActorGuard.RequirePlatformActor(currentActor);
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
