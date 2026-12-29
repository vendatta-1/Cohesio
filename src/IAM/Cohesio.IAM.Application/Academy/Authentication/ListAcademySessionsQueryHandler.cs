using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.IAM.Application.Academy;
using Cohesio.IAM.Application.Authentication;

namespace Cohesio.IAM.Application.Academy.Authentication;

/// <summary>
/// Handles <see cref="ListAcademySessionsQuery"/> for the authenticated Academy account.
/// </summary>
public sealed class ListAcademySessionsQueryHandler(
    ICurrentActor currentActor,
    IAcademyAuthenticationService authenticationService)
    : IQueryHandler<ListAcademySessionsQuery, IReadOnlyList<AuthSessionDto>>
{
    /// <summary>Lists authentication sessions for the authenticated Academy account.</summary>
    public Task<Result<IReadOnlyList<AuthSessionDto>>> Handle(
        ListAcademySessionsQuery request,
        CancellationToken cancellationToken)
    {
        var actorResult = AcademyActorGuard.RequireAcademyActor(currentActor, request.AcademyId);
        if (actorResult.IsFailure)
            return Task.FromResult(Result.Failure<IReadOnlyList<AuthSessionDto>>(actorResult.Error));

        return authenticationService.ListSessionsAsync(
            request.AcademyId,
            actorResult.Value.ActorId,
            cancellationToken);
    }
}
