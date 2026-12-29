using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.IAM.Application.Tenant;

namespace Cohesio.IAM.Application.Tenant.Authentication;

/// <summary>
/// Handles <see cref="RevokeTenantSessionCommand"/> for the authenticated Tenant Account.
/// </summary>
public sealed class RevokeTenantSessionCommandHandler(
    ICurrentActor currentActor,
    ITenantAuthenticationService authenticationService)
    : ICommandHandler<RevokeTenantSessionCommand>
{
    /// <summary>Revokes the specified Tenant session if owned by the caller.</summary>
    public Task<Result> Handle(
        RevokeTenantSessionCommand request,
        CancellationToken cancellationToken)
    {
        var actorResult = TenantActorGuard.RequireTenantActor(currentActor);
        if (actorResult.IsFailure)
            return Task.FromResult(Result.Failure(actorResult.Error));

        return authenticationService.RevokeSessionAsync(
            actorResult.Value.ActorId,
            request.SessionId,
            cancellationToken);
    }
}
