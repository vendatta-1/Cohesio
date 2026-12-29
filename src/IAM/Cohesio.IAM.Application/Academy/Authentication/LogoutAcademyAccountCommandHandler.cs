using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.IAM.Application.Academy;

namespace Cohesio.IAM.Application.Academy.Authentication;

/// <summary>
/// Handles <see cref="LogoutAcademyAccountCommand"/> for the authenticated Academy account.
/// </summary>
public sealed class LogoutAcademyAccountCommandHandler(
    ICurrentActor currentActor,
    IAcademyAuthenticationService authenticationService)
    : ICommandHandler<LogoutAcademyAccountCommand>
{
    /// <summary>Revokes the requested Academy session(s).</summary>
    public Task<Result> Handle(
        LogoutAcademyAccountCommand request,
        CancellationToken cancellationToken)
    {
        var actorResult = AcademyActorGuard.RequireAcademyActor(currentActor, request.AcademyId);
        if (actorResult.IsFailure)
            return Task.FromResult(Result.Failure(actorResult.Error));

        return authenticationService.LogoutAsync(
            request.AcademyId,
            actorResult.Value.ActorId,
            request.SessionId,
            request.RevokeAllSessions,
            cancellationToken);
    }
}
