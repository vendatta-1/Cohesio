using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Abstractions.Time;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.BuildingBlocks.Domain.Exceptions;
using Cohesio.IAM.Application.Tenant.Abstractions;
using Cohesio.IAM.Application.Tenant.Errors;
using Cohesio.IAM.Domain.Tenant.Delegations;

namespace Cohesio.IAM.Application.Tenant.Delegations.Revoke;

/// <summary>Handles <see cref="RevokeTenantDelegationCommand"/> by revoking delegated assignment authority.</summary>
public sealed class RevokeTenantDelegationCommandHandler(
    ITenantAuthorizationDelegationRepository delegationRepository,
    ITenantIamUnitOfWork unitOfWork,
    ICurrentActor currentActor,
    IClock clock) : ICommandHandler<RevokeTenantDelegationCommand>
{
    /// <summary>Revokes the target Tenant delegation without erasing previously created role assignments.</summary>
    public async Task<Result> Handle(RevokeTenantDelegationCommand request, CancellationToken cancellationToken)
    {
        var delegation = await delegationRepository.GetByIdAsync(
            new TenantAuthorizationDelegationId(request.DelegationId),
            cancellationToken);

        if (delegation is null)
            return Result.Failure(TenantIamErrors.DelegationNotFound(request.DelegationId));

        var actorResult = TenantActorGuard.RequireControlPlaneActor(currentActor, delegation.TenantId);
        if (actorResult.IsFailure)
            return Result.Failure(actorResult.Error);

        try
        {
            delegation.Revoke(clock.UtcNow, actorResult.Value, request.Reason);
            return await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DomainRuleViolationException ex)
        {
            return Result.Failure(TenantIamErrors.DomainRuleViolation(ex.Message));
        }
    }
}
