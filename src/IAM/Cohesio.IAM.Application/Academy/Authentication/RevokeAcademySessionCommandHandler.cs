using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.IAM.Application.Academy;

namespace Cohesio.IAM.Application.Academy.Authentication;

/// <summary>
/// Handles <see cref="RevokeAcademySessionCommand"/> for the authenticated Academy account.
/// </summary>
public sealed class RevokeAcademySessionCommandHandler(
    ICurrentActor currentActor,
    IAcademyAuthenticationService authenticationService)
    : ICommandHandler<RevokeAcademySessionCommand>
{
    /// <summary>Revokes the specified Academy session if owned by the caller.</summary>
    public Task<Result> Handle(
        RevokeAcademySessionCommand request,
        CancellationToken cancellationToken)
    {
        var actorResult = AcademyActorGuard.RequireAcademyActor(currentActor, request.AcademyId);
        if (actorResult.IsFailure)
            return Task.FromResult(Result.Failure(actorResult.Error));

        return authenticationService.RevokeSessionAsync(
            request.AcademyId,
            actorResult.Value.ActorId,
            request.SessionId,
            cancellationToken);
    }
}
