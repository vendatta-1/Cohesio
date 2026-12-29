using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.IAM.Application.Academy;

namespace Cohesio.IAM.Application.Academy.Authentication;

/// <summary>
/// Handles <see cref="LinkAcademyExternalLoginCommand"/> for the currently authenticated Academy account.
/// </summary>
public sealed class LinkAcademyExternalLoginCommandHandler(
    ICurrentActor currentActor,
    IAcademyAuthenticationService authenticationService)
    : ICommandHandler<LinkAcademyExternalLoginCommand>
{
    /// <summary>Links an external login to the authenticated Academy account.</summary>
    public Task<Result> Handle(
        LinkAcademyExternalLoginCommand request,
        CancellationToken cancellationToken)
    {
        var actorResult = AcademyActorGuard.RequireAcademyActor(currentActor, request.AcademyId);
        if (actorResult.IsFailure)
            return Task.FromResult(Result.Failure(actorResult.Error));

        return authenticationService.LinkExternalLoginAsync(
            request.AcademyId,
            actorResult.Value.ActorId,
            request.Claims,
            cancellationToken);
    }
}
