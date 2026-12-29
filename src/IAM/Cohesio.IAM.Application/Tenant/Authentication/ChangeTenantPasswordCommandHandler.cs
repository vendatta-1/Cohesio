using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;

namespace Cohesio.IAM.Application.Tenant.Authentication;

/// <summary>
/// Handles <see cref="ChangeTenantPasswordCommand"/> for the authenticated Tenant Account.
/// </summary>
public sealed class ChangeTenantPasswordCommandHandler(
    ICurrentActor currentActor,
    ITenantAuthenticationService authenticationService)
    : ICommandHandler<ChangeTenantPasswordCommand>
{
    /// <summary>Changes the authenticated Tenant Account's password.</summary>
    public Task<Result> Handle(
        ChangeTenantPasswordCommand request,
        CancellationToken cancellationToken)
    {
        var actorResult = TenantActorGuard.RequireTenantActor(currentActor);
        if (actorResult.IsFailure)
            return Task.FromResult(Result.Failure(actorResult.Error));

        return authenticationService.ChangePasswordAsync(
            actorResult.Value.ActorId,
            request.CurrentPassword,
            request.NewPassword,
            cancellationToken);
    }
}
