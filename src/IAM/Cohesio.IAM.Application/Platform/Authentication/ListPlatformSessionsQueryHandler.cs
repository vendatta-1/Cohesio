using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.IAM.Application.Authentication;
using Cohesio.IAM.Application.Platform;

namespace Cohesio.IAM.Application.Platform.Authentication;

/// <summary>
/// Handles <see cref="ListPlatformSessionsQuery"/> for the currently authenticated Platform Operator.
/// </summary>
public sealed class ListPlatformSessionsQueryHandler(
    ICurrentActor currentActor,
    IPlatformAuthenticationService authenticationService)
    : IQueryHandler<ListPlatformSessionsQuery, IReadOnlyList<AuthSessionDto>>
{
    /// <summary>Lists authentication sessions for the authenticated Platform Operator.</summary>
    public Task<Result<IReadOnlyList<AuthSessionDto>>> Handle(
        ListPlatformSessionsQuery request,
        CancellationToken cancellationToken)
    {
        var actorResult = PlatformActorGuard.RequirePlatformActor(currentActor);
        if (actorResult.IsFailure)
            return Task.FromResult(Result.Failure<IReadOnlyList<AuthSessionDto>>(actorResult.Error));

        return authenticationService.ListSessionsAsync(actorResult.Value.ActorId, cancellationToken);
    }
}
