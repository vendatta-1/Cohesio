using System;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Actors;
using Cohesio.BuildingBlocks.Application.Abstractions.Time;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.BuildingBlocks.Application.Results;
using Cohesio.BuildingBlocks.Domain.Exceptions;
using Cohesio.IAM.Application.Academy.Abstractions;
using Cohesio.IAM.Application.Academy.Errors;
using Cohesio.IAM.Domain.Academy.Delegations;
using Cohesio.IAM.Domain.Academy.Memberships;
using Cohesio.IAM.Domain.Academy.Roles;
using Cohesio.IAM.Domain.Academy.Scopes;

namespace Cohesio.IAM.Application.Academy.Delegations.Create;

/// <summary>
/// Handles <see cref="CreateAcademyDelegationCommand"/> validating memberships, role protection, and Branch ownership.
/// </summary>
public sealed class CreateAcademyDelegationCommandHandler(
    IAcademyMembershipRepository membershipRepository,
    IAcademyRoleRepository roleRepository,
    IAcademyAuthorizationDelegationRepository delegationRepository,
    IAcademyBranchValidator branchValidator,
    IAcademyIamUnitOfWork unitOfWork,
    ICurrentActor currentActor,
    IClock clock) : ICommandHandler<CreateAcademyDelegationCommand, Guid>
{
    /// <summary>Creates and persists an Academy authorization delegation after enforcing Academy and Branch invariants.</summary>
    public async Task<Result<Guid>> Handle(CreateAcademyDelegationCommand request, CancellationToken cancellationToken)
    {
        var actorResult = AcademyActorGuard.RequireAcademyActor(currentActor, request.AcademyId);
        if (actorResult.IsFailure)
            return Result.Failure<Guid>(actorResult.Error);

        var delegatorId = new AcademyMembershipId(request.DelegatorMembershipId);
        var delegateId = new AcademyMembershipId(request.DelegateMembershipId);
        var roleId = new AcademyRoleId(request.AllowedRoleId);

        var delegator = await membershipRepository.GetByIdAsync(delegatorId, cancellationToken);
        if (delegator is null || delegator.AcademyId != request.AcademyId || !delegator.IsEligibleForAuthorization)
            return Result.Failure<Guid>(AcademyIamErrors.MembershipNotEligible(request.DelegatorMembershipId));

        var delegateMembership = await membershipRepository.GetByIdAsync(delegateId, cancellationToken);
        if (delegateMembership is null || delegateMembership.AcademyId != request.AcademyId || !delegateMembership.IsEligibleForAuthorization)
            return Result.Failure<Guid>(AcademyIamErrors.MembershipNotEligible(request.DelegateMembershipId));

        var role = await roleRepository.GetByIdAsync(roleId, cancellationToken);
        if (role is null || role.AcademyId != request.AcademyId)
            return Result.Failure<Guid>(AcademyIamErrors.RoleNotFound(request.AllowedRoleId));

        if (!role.IsActive)
            return Result.Failure<Guid>(AcademyIamErrors.RoleInactive(request.AllowedRoleId));

        if (role.IsProtected)
            return Result.Failure<Guid>(AcademyIamErrors.DelegationRequired($"Protected Academy role '{role.Code}' cannot be delegated."));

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
            var nowUtc = clock.UtcNow;
            var scope = AcademyScope.Create(request.ScopeType, request.ScopeId);
            var delegationId = AcademyAuthorizationDelegationId.New();

            var delegation = AcademyAuthorizationDelegation.Create(
                delegationId,
                request.AcademyId,
                delegatorId,
                delegateId,
                roleId,
                scope,
                nowUtc,
                request.EffectiveFromUtc ?? nowUtc,
                request.EffectiveUntilUtc,
                actorResult.Value,
                request.ActivateImmediately);

            await delegationRepository.AddAsync(delegation, cancellationToken);
            var saveResult = await unitOfWork.SaveChangesAsync(cancellationToken);
            if (saveResult.IsFailure)
                return Result.Failure<Guid>(saveResult.Error);

            return Result.Success(delegationId.Value);
        }
        catch (DomainRuleViolationException ex)
        {
            return Result.Failure<Guid>(AcademyIamErrors.DomainRuleViolation(ex.Message));
        }
    }
}
