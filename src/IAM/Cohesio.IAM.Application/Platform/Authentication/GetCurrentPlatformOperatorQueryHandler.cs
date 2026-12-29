using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.IAM.Application.Platform;

namespace Cohesio.IAM.Application.Platform.Authentication;

/// <summary>
/// Handles <see cref="GetCurrentPlatformOperatorQuery"/> by returning the authenticated Platform Operator's safe profile.
/// </summary>
public sealed class GetCurrentPlatformOperatorQueryHandler(
    ICurrentActor currentActor,
    IPlatformAuthenticationService authenticationService)
    : IQueryHandler<GetCurrentPlatformOperatorQuery, PlatformCurrentOperatorDto>
{
    /// <summary>Retrieves the current Platform Operator summary.</summary>
    public Task<Result<PlatformCurrentOperatorDto>> Handle(
        GetCurrentPlatformOperatorQuery request,
        CancellationToken cancellationToken)
    {
        var actorResult = PlatformActorGuard.RequirePlatformActor(currentActor);
        if (actorResult.IsFailure)
            return Task.FromResult(Result.Failure<PlatformCurrentOperatorDto>(actorResult.Error));

        return authenticationService.GetCurrentOperatorAsync(actorResult.Value.ActorId, cancellationToken);
    }
}
