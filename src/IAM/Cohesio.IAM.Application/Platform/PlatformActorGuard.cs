using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.BuildingBlocks.Domain.Enums;
using Cohesio.BuildingBlocks.Domain.Identifiers;
using Cohesio.IAM.Application.Platform.Errors;

namespace Cohesio.IAM.Application.Platform;

internal static class PlatformActorGuard
{
    public static Result<ActorReference> RequirePlatformActor(ICurrentActor currentActor)
    {
        var actor = currentActor.Actor;
        if (actor is null)
            return Result.Failure<ActorReference>(PlatformIamErrors.ActorRequired());

        if (actor.IdentityContext != IdentityContext.Platform)
            return Result.Failure<ActorReference>(PlatformIamErrors.InvalidActorContext());

        return Result.Success(actor);
    }
}
