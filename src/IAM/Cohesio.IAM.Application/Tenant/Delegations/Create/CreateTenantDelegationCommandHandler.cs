using System;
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
using Cohesio.IAM.Domain.Tenant.Memberships;
using Cohesio.IAM.Domain.Tenant.Roles;
using Cohesio.IAM.Domain.Tenant.Scopes;

namespace Cohesio.IAM.Application.Tenant.Delegations.Create;

public sealed class CreateTenantDelegationCommandHandler(
    ITenantMembershipRepository membershipRepository,
    ITenantRoleRepository roleRepository,
    ITenantAuthorizationDelegationRepository delegationRepository,
    ITenantIamUnitOfWork unitOfWork,
    ICurrentActor currentActor,
    IClock clock) : ICommandHandler<CreateTenantDelegationCommand, Guid>
{
    public async Task<Result<Guid>> Handle(CreateTenantDelegationCommand request, CancellationToken cancellationToken)
    {
        var actorResult = TenantActorGuard.RequireControlPlaneActor(currentActor, request.TenantId);
        if (actorResult.IsFailure)
            return Result.Failure<Guid>(actorResult.Error);

        var grantingId = new TenantMembershipId(request.GrantingMembershipId);
        var delegateId = new TenantMembershipId(request.DelegateMembershipId);
        var roleId = new TenantRoleId(request.AllowedRoleId);

        var granting = await membershipRepository.GetByIdAsync(grantingId, cancellationToken);
        if (granting is null || granting.TenantId != request.TenantId || !granting.IsEligibleForAuthorization)
            return Result.Failure<Guid>(TenantIamErrors.MembershipNotEligible(request.GrantingMembershipId));

        var delegateMembership = await membershipRepository.GetByIdAsync(delegateId, cancellationToken);
        if (delegateMembership is null || delegateMembership.TenantId != request.TenantId || !delegateMembership.IsEligibleForAuthorization)
            return Result.Failure<Guid>(TenantIamErrors.MembershipNotEligible(request.DelegateMembershipId));

        var role = await roleRepository.GetByIdAsync(roleId, cancellationToken);
        if (role is null)
            return Result.Failure<Guid>(TenantIamErrors.RoleNotFound(request.AllowedRoleId));

        if (!role.IsActive)
            return Result.Failure<Guid>(TenantIamErrors.RoleInactive(request.AllowedRoleId));

        if (!role.IsAssignableToTenant(request.TenantId))
            return Result.Failure<Guid>(TenantIamErrors.RoleNotAssignableToTenant(request.AllowedRoleId, request.TenantId));

        try
        {
            var nowUtc = clock.UtcNow;
            var scope = TenantScope.Create(request.ScopeType, request.ScopeId);
            var delegationId = TenantAuthorizationDelegationId.New();

            var delegation = TenantAuthorizationDelegation.Create(
                delegationId,
                request.TenantId,
                grantingId,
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
            return Result.Failure<Guid>(TenantIamErrors.DomainRuleViolation(ex.Message));
        }
    }
}
