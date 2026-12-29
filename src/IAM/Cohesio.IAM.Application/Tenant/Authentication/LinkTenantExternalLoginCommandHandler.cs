using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.IAM.Application.Tenant;

namespace Cohesio.IAM.Application.Tenant.Authentication;

/// <summary>
/// Handles <see cref="LinkTenantExternalLoginCommand"/> for the currently authenticated Tenant Account.
/// </summary>
public sealed class LinkTenantExternalLoginCommandHandler(
    ICurrentActor currentActor,
    ITenantAuthenticationService authenticationService)
    : ICommandHandler<LinkTenantExternalLoginCommand>
{
    /// <summary>Links the external identity to the authenticated Tenant Account.</summary>
    public Task<Result> Handle(
        LinkTenantExternalLoginCommand request,
        CancellationToken cancellationToken)
    {
        var actorResult = TenantActorGuard.RequireTenantActor(currentActor);
        if (actorResult.IsFailure)
            return Task.FromResult(Result.Failure(actorResult.Error));

        return authenticationService.LinkExternalLoginAsync(
            actorResult.Value.ActorId,
            request.Claims,
            cancellationToken);
    }
}
