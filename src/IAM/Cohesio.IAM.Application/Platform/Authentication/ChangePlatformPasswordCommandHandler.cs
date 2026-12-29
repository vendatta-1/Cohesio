using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.IAM.Application.Platform;

namespace Cohesio.IAM.Application.Platform.Authentication;

/// <summary>
/// Handles <see cref="ChangePlatformPasswordCommand"/> for the currently authenticated Platform Operator.
/// </summary>
public sealed class ChangePlatformPasswordCommandHandler(
    ICurrentActor currentActor,
    IPlatformAuthenticationService authenticationService)
    : ICommandHandler<ChangePlatformPasswordCommand>
{
    /// <summary>Changes the authenticated Platform Operator's password and rotates sessions.</summary>
    public Task<Result> Handle(
        ChangePlatformPasswordCommand request,
        CancellationToken cancellationToken)
    {
        var actorResult = PlatformActorGuard.RequirePlatformActor(currentActor);
        if (actorResult.IsFailure)
            return Task.FromResult(Result.Failure(actorResult.Error));

        return authenticationService.ChangePasswordAsync(
            actorResult.Value.ActorId,
            request.CurrentPassword,
            request.NewPassword,
            cancellationToken);
    }
}
