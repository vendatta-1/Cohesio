using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Abstractions.Time;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.BuildingBlocks.Domain.Enums;
using Cohesio.BuildingBlocks.Domain.Exceptions;
using Cohesio.IAM.Application.Tenant.Abstractions;
using Cohesio.IAM.Application.Tenant.Errors;
using Cohesio.IAM.Domain.Tenant.Delegations;
using Cohesio.IAM.Domain.Tenant.Memberships;
using Cohesio.IAM.Domain.Tenant.RoleAssignments;
using Cohesio.IAM.Domain.Tenant.Roles;
using Cohesio.IAM.Domain.Tenant.Scopes;

namespace Cohesio.IAM.Application.Tenant.RoleAssignments.Assign;

public sealed class AssignTenantRoleCommandHandler(
    ITenantMembershipRepository membershipRepository,
    ITenantRoleRepository roleRepository,
    ITenantRoleAssignmentRepository assignmentRepository,
    ITenantAuthorizationDelegationRepository delegationRepository,
    ITenantIamUnitOfWork unitOfWork,
    ICurrentActor currentActor,
    IClock clock) : ICommandHandler<AssignTenantRoleCommand, Guid>
{
    public async Task<Result<Guid>> Handle(AssignTenantRoleCommand request, CancellationToken cancellationToken)
    {
        var membershipId = new TenantMembershipId(request.MembershipId);
        var membership = await membershipRepository.GetByIdAsync(membershipId, cancellationToken);
        if (membership is null)
            return Result.Failure<Guid>(TenantIamErrors.MembershipNotFound(request.MembershipId));

        var actorResult = TenantActorGuard.RequireControlPlaneActor(currentActor, membership.TenantId);
        if (actorResult.IsFailure)
            return Result.Failure<Guid>(actorResult.Error);

        if (membership.Status == TenantMembershipStatus.Revoked)
            return Result.Failure<Guid>(TenantIamErrors.MembershipNotEligible(request.MembershipId));

        var roleId = new TenantRoleId(request.RoleId);
        var role = await roleRepository.GetByIdAsync(roleId, cancellationToken);
        if (role is null)
            return Result.Failure<Guid>(TenantIamErrors.RoleNotFound(request.RoleId));

        if (!role.IsActive)
            return Result.Failure<Guid>(TenantIamErrors.RoleInactive(request.RoleId));

        if (!role.IsAssignableToTenant(membership.TenantId))
            return Result.Failure<Guid>(TenantIamErrors.RoleNotAssignableToTenant(request.RoleId, membership.TenantId));

        try
        {
            var actor = actorResult.Value;
            var nowUtc = clock.UtcNow;
            var scope = TenantScope.Create(request.ScopeType, request.ScopeId);

            TenantMembershipId? assigningMembershipId = request.AssigningMembershipId.HasValue
                ? new TenantMembershipId(request.AssigningMembershipId.Value)
                : null;

            TenantAuthorizationDelegationId? matchedDelegationId = null;

            if (actor.ActorType == ActorType.Human && actor.IdentityContext == IdentityContext.Tenant)
            {
                if (!assigningMembershipId.HasValue)
                {
                    return Result.Failure<Guid>(TenantIamErrors.DelegationRequired(
                        "Human Tenant role assignments require an assigning membership and active delegation."));
                }

                var assigningMembership = await membershipRepository.GetByIdAsync(assigningMembershipId.Value, cancellationToken);
                if (assigningMembership is null ||
                    assigningMembership.TenantId != membership.TenantId ||
                    !assigningMembership.IsEligibleForAuthorization)
                {
                    return Result.Failure<Guid>(TenantIamErrors.MembershipNotEligible(assigningMembershipId.Value.Value));
                }

                var delegations = await delegationRepository.GetByDelegateMembershipIdAsync(
                    assigningMembershipId.Value,
                    cancellationToken);

                var matchingDelegation = delegations.FirstOrDefault(d =>
                    d.TenantId == membership.TenantId && d.CanDelegate(roleId, scope, nowUtc));

                if (matchingDelegation is null)
                {
                    return Result.Failure<Guid>(TenantIamErrors.DelegationRequired(
                        $"Membership '{assigningMembershipId.Value.Value}' has no active delegation to assign role '{role.Code}' at scope '{scope.ScopeType}'."));
                }

                matchedDelegationId = matchingDelegation.Id;
            }

            var assignmentId = TenantRoleAssignmentId.New();
            var assignment = TenantRoleAssignment.Create(
                assignmentId,
                membership.TenantId,
                membershipId,
                roleId,
                scope,
                nowUtc,
                request.EffectiveFromUtc ?? nowUtc,
                request.EffectiveUntilUtc,
                actor,
                assigningMembershipId,
                matchedDelegationId,
                request.ActivateImmediately);

            await assignmentRepository.AddAsync(assignment, cancellationToken);
            var saveResult = await unitOfWork.SaveChangesAsync(cancellationToken);
            if (saveResult.IsFailure)
                return Result.Failure<Guid>(saveResult.Error);

            return Result.Success(assignmentId.Value);
        }
        catch (DomainRuleViolationException ex)
        {
            return Result.Failure<Guid>(TenantIamErrors.DomainRuleViolation(ex.Message));
        }
    }
}
