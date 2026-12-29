using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.IAM.Application.Platform;

namespace Cohesio.IAM.Application.Platform.Authentication;

/// <summary>
/// Handles <see cref="SignOutPlatformOperatorCommand"/> after verifying the caller holds a Platform-context actor identity.
/// </summary>
public sealed class SignOutPlatformOperatorCommandHandler(
    ICurrentActor currentActor,
    IPlatformAuthenticationService authenticationService)
    : ICommandHandler<SignOutPlatformOperatorCommand>
{
    /// <summary>Revokes the requested Platform session(s) for the authenticated operator.</summary>
    public Task<Result> Handle(
        SignOutPlatformOperatorCommand request,
        CancellationToken cancellationToken)
    {
        var actorResult = PlatformActorGuard.RequirePlatformActor(currentActor);
        if (actorResult.IsFailure)
            return Task.FromResult(Result.Failure(actorResult.Error));

        return authenticationService.SignOutAsync(
            actorResult.Value.ActorId,
            request.SessionId,
            request.RevokeAllSessions,
            cancellationToken);
    }
}
