using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.IAM.Application.Academy;

namespace Cohesio.IAM.Application.Academy.Authentication;

/// <summary>
/// Handles <see cref="ChangeAcademyPasswordCommand"/> for the authenticated Academy account.
/// </summary>
public sealed class ChangeAcademyPasswordCommandHandler(
    ICurrentActor currentActor,
    IAcademyAuthenticationService authenticationService)
    : ICommandHandler<ChangeAcademyPasswordCommand>
{
    /// <summary>Changes the authenticated Academy account's password.</summary>
    public Task<Result> Handle(
        ChangeAcademyPasswordCommand request,
        CancellationToken cancellationToken)
    {
        var actorResult = AcademyActorGuard.RequireAcademyActor(currentActor, request.AcademyId);
        if (actorResult.IsFailure)
            return Task.FromResult(Result.Failure(actorResult.Error));

        return authenticationService.ChangePasswordAsync(
            request.AcademyId,
            actorResult.Value.ActorId,
            request.CurrentPassword,
            request.NewPassword,
            cancellationToken);
    }
}
