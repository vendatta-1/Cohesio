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
using Cohesio.IAM.Application.Academy.Abstractions;
using Cohesio.IAM.Application.Academy.Errors;
using Cohesio.IAM.Domain.Academy.Delegations;
using Cohesio.IAM.Domain.Academy.Memberships;
using Cohesio.IAM.Domain.Academy.RoleAssignments;
using Cohesio.IAM.Domain.Academy.Roles;
using Cohesio.IAM.Domain.Academy.Scopes;

namespace Cohesio.IAM.Application.Academy.RoleAssignments.Assign;

/// <summary>
/// Handles <see cref="AssignAcademyRoleCommand"/> by validating Academy isolation, Branch ownership via
/// <see cref="IAcademyBranchValidator"/>, role eligibility, protected-role safeguards, and administrative delegation (ADR-0022).
/// </summary>
public sealed class AssignAcademyRoleCommandHandler(
    IAcademyMembershipRepository membershipRepository,
    IAcademyRoleRepository roleRepository,
    IAcademyRoleAssignmentRepository assignmentRepository,
    IAcademyAuthorizationDelegationRepository delegationRepository,
    IAcademyBranchValidator branchValidator,
    IAcademyIamUnitOfWork unitOfWork,
    ICurrentActor currentActor,
    IClock clock) : ICommandHandler<AssignAcademyRoleCommand, Guid>
{
    /// <summary>Validates all Academy/Branch/Delegation invariants and persists the new scoped role assignment.</summary>
    public async Task<Result<Guid>> Handle(AssignAcademyRoleCommand request, CancellationToken cancellationToken)
    {
        var actorResult = AcademyActorGuard.RequireAcademyActor(currentActor, request.AcademyId);
        if (actorResult.IsFailure)
            return Result.Failure<Guid>(actorResult.Error);

        var membershipId = new AcademyMembershipId(request.MembershipId);
        var membership = await membershipRepository.GetByIdAsync(membershipId, cancellationToken);
        if (membership is null || membership.AcademyId != request.AcademyId)
            return Result.Failure<Guid>(AcademyIamErrors.MembershipNotFound(request.MembershipId));

        if (membership.Status == AcademyMembershipStatus.Revoked)
            return Result.Failure<Guid>(AcademyIamErrors.MembershipNotEligible(request.MembershipId));

        var roleId = new AcademyRoleId(request.RoleId);
        var role = await roleRepository.GetByIdAsync(roleId, cancellationToken);
        if (role is null || role.AcademyId != request.AcademyId)
            return Result.Failure<Guid>(AcademyIamErrors.RoleNotFound(request.RoleId));

        if (!role.IsActive)
            return Result.Failure<Guid>(AcademyIamErrors.RoleInactive(request.RoleId));

        // Validate Branch belongs to this Academy before assigning a Branch-scoped role (ADR-0022 §4.2)
        if (request.ScopeType == AcademyScopeType.Branch)
        {
            var validBranch = await branchValidator.BranchBelongsToAcademyAsync(
                request.AcademyId,
                request.ScopeId,
                cancellationToken);

            if (!validBranch)
                return Result.Failure<Guid>(AcademyIamErrors.BranchNotInAcademy(request.ScopeId, request.AcademyId));
        }

        try
        {
            var actor = actorResult.Value;
            var nowUtc = clock.UtcNow;
            var scope = AcademyScope.Create(request.ScopeType, request.ScopeId);

            AcademyMembershipId? assigningMembershipId = request.AssigningMembershipId.HasValue
                ? new AcademyMembershipId(request.AssigningMembershipId.Value)
                : null;

            AcademyAuthorizationDelegationId? matchedDelegationId = null;

            if (actor.ActorType == ActorType.Human)
            {
                if (role.IsProtected)
                {
                    return Result.Failure<Guid>(AcademyIamErrors.DelegationRequired(
                        $"Protected role '{role.Code}' cannot be assigned through ordinary role assignment."));
                }

                if (!assigningMembershipId.HasValue)
                {
                    return Result.Failure<Guid>(AcademyIamErrors.DelegationRequired(
                        "Human Academy role assignments require an assigning membership and active delegation."));
                }

                var assigningMembership = await membershipRepository.GetByIdAsync(assigningMembershipId.Value, cancellationToken);
                if (assigningMembership is null ||
                    assigningMembership.AcademyId != request.AcademyId ||
                    !assigningMembership.IsEligibleForAuthorization)
                {
                    return Result.Failure<Guid>(AcademyIamErrors.MembershipNotEligible(assigningMembershipId.Value.Value));
                }

                var delegations = await delegationRepository.GetByDelegateMembershipIdAsync(
                    assigningMembershipId.Value,
                    cancellationToken);

                var matchingDelegation = delegations.FirstOrDefault(d =>
                    d.AcademyId == request.AcademyId && d.CanDelegate(roleId, scope, nowUtc));

                if (matchingDelegation is null)
                {
                    return Result.Failure<Guid>(AcademyIamErrors.DelegationRequired(
                        $"Membership '{assigningMembershipId.Value.Value}' has no active delegation to assign role '{role.Code}' at scope '{scope.ScopeType}'."));
                }

                matchedDelegationId = matchingDelegation.Id;
            }

            var assignmentId = AcademyRoleAssignmentId.New();
            var assignment = AcademyRoleAssignment.Create(
                assignmentId,
                request.AcademyId,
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
            return Result.Failure<Guid>(AcademyIamErrors.DomainRuleViolation(ex.Message));
        }
    }
}
