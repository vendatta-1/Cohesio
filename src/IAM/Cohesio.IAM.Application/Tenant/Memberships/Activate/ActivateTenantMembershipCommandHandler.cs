using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Abstractions.Time;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.BuildingBlocks.Domain.Exceptions;
using Cohesio.IAM.Application.Tenant.Abstractions;
using Cohesio.IAM.Application.Tenant.Errors;
using Cohesio.IAM.Domain.Tenant.Memberships;

namespace Cohesio.IAM.Application.Tenant.Memberships.Activate;

/// <summary>
/// Handles <see cref="ActivateTenantMembershipCommand"/> after verifying the underlying TenantAccount is active.
/// </summary>
public sealed class ActivateTenantMembershipCommandHandler(
    ITenantAccountRepository accountRepository,
    ITenantMembershipRepository membershipRepository,
    ITenantIamUnitOfWork unitOfWork,
    ICurrentActor currentActor,
    IClock clock) : ICommandHandler<ActivateTenantMembershipCommand>
{
    /// <summary>Activates a pending Tenant membership when its account is active and actor belongs to the Tenant or Control Plane.</summary>
    public async Task<Result> Handle(ActivateTenantMembershipCommand request, CancellationToken cancellationToken)
    {
        var membership = await membershipRepository.GetByIdAsync(new TenantMembershipId(request.MembershipId), cancellationToken);
        if (membership is null)
            return Result.Failure(TenantIamErrors.MembershipNotFound(request.MembershipId));

        var actorResult = TenantActorGuard.RequireControlPlaneActor(currentActor, membership.TenantId);
        if (actorResult.IsFailure)
            return Result.Failure(actorResult.Error);

        var account = await accountRepository.GetByIdAsync(membership.TenantAccountId, cancellationToken);
        if (account is null || !account.IsEligibleForAuthentication)
            return Result.Failure(TenantIamErrors.AccountNotEligible(membership.TenantAccountId.Value));

        try
        {
            membership.Activate(clock.UtcNow, actorResult.Value);
            return await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DomainRuleViolationException ex)
        {
            return Result.Failure(TenantIamErrors.DomainRuleViolation(ex.Message));
        }
    }
}
