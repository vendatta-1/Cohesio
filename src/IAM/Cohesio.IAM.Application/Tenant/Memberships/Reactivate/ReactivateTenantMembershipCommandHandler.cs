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

namespace Cohesio.IAM.Application.Tenant.Memberships.Reactivate;

/// <summary>
/// Handles <see cref="ReactivateTenantMembershipCommand"/> by reinstating a suspended membership when its account is active.
/// </summary>
public sealed class ReactivateTenantMembershipCommandHandler(
    ITenantAccountRepository accountRepository,
    ITenantMembershipRepository membershipRepository,
    ITenantIamUnitOfWork unitOfWork,
    ICurrentActor currentActor,
    IClock clock) : ICommandHandler<ReactivateTenantMembershipCommand>
{
    /// <summary>Reinstates the suspended Tenant membership and persists the state change.</summary>
    public async Task<Result> Handle(ReactivateTenantMembershipCommand request, CancellationToken cancellationToken)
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
            membership.Reactivate(clock.UtcNow, actorResult.Value);
            return await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DomainRuleViolationException ex)
        {
            return Result.Failure(TenantIamErrors.DomainRuleViolation(ex.Message));
        }
    }
}
