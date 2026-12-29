using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.IAM.Application.Platform;

namespace Cohesio.IAM.Application.Platform.Authentication;

/// <summary>
/// Handles <see cref="RevokePlatformSessionCommand"/> for the authenticated Platform Operator.
/// </summary>
public sealed class RevokePlatformSessionCommandHandler(
    ICurrentActor currentActor,
    IPlatformAuthenticationService authenticationService)
    : ICommandHandler<RevokePlatformSessionCommand>
{
    /// <summary>Revokes the specified session if it belongs to the authenticated Platform Operator.</summary>
    public Task<Result> Handle(
        RevokePlatformSessionCommand request,
        CancellationToken cancellationToken)
    {
        var actorResult = PlatformActorGuard.RequirePlatformActor(currentActor);
        if (actorResult.IsFailure)
            return Task.FromResult(Result.Failure(actorResult.Error));

        return authenticationService.RevokeSessionAsync(
            actorResult.Value.ActorId,
            request.SessionId,
            cancellationToken);
    }
}
