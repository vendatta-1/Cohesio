using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.IAM.Application.Tenant;

namespace Cohesio.IAM.Application.Tenant.Authentication;

/// <summary>
/// Handles <see cref="SignOutTenantAccountCommand"/> for the authenticated Tenant Account.
/// </summary>
public sealed class SignOutTenantAccountCommandHandler(
    ICurrentActor currentActor,
    ITenantAuthenticationService authenticationService)
    : ICommandHandler<SignOutTenantAccountCommand>
{
    /// <summary>Revokes the specified Tenant session(s).</summary>
    public Task<Result> Handle(
        SignOutTenantAccountCommand request,
        CancellationToken cancellationToken)
    {
        var actorResult = TenantActorGuard.RequireTenantActor(currentActor);
        if (actorResult.IsFailure)
            return Task.FromResult(Result.Failure(actorResult.Error));

        return authenticationService.SignOutAsync(
            actorResult.Value.ActorId,
            request.SessionId,
            request.RevokeAllSessions,
            cancellationToken);
    }
}
