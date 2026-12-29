using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Time;
using Cohesio.IAM.Application.Tenant.Abstractions;
using Cohesio.IAM.Domain.Tenant.Permissions;

namespace Cohesio.IAM.Application.Tenant.Authorization;

public sealed class TenantAuthorizationService(
    ITenantAccountRepository accountRepository,
    ITenantMembershipRepository membershipRepository,
    ITenantPermissionRepository permissionRepository,
    ITenantRoleAssignmentRepository assignmentRepository,
    ITenantRoleRepository roleRepository,
    IClock clock) : ITenantAuthorizationService
{
    public async Task<TenantAuthorizationDecision> AuthorizeAsync(
        TenantAuthorizationRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.AccountId.IsEmpty ||
            request.MembershipId.IsEmpty ||
            request.TenantId == Guid.Empty ||
            string.IsNullOrWhiteSpace(request.PermissionCode) ||
            request.TargetScope is null)
        {
            return TenantAuthorizationDecision.Deny("Invalid Tenant authorization request.");
        }

        TenantPermissionCode permissionCode;
        try
        {
            permissionCode = new TenantPermissionCode(request.PermissionCode);
        }
        catch
        {
            return TenantAuthorizationDecision.Deny("Unknown or invalid Tenant permission code.");
        }

        // 1. Account must exist and be Active
        var account = await accountRepository.GetByIdAsync(request.AccountId, cancellationToken);
        if (account is null || !account.IsEligibleForAuthentication)
            return TenantAuthorizationDecision.Deny("Tenant account does not exist or is not active.");

        // 2. Membership must exist, belong to Account and target Tenant, and be Active
        var membership = await membershipRepository.GetByIdAsync(request.MembershipId, cancellationToken);
        if (membership is null ||
            membership.TenantAccountId != request.AccountId ||
            membership.TenantId != request.TenantId ||
            !membership.IsEligibleForAuthorization)
        {
            return TenantAuthorizationDecision.Deny("Tenant membership is invalid, mismatched, or not active.");
        }

        // 3. Permission must exist and be Active
        var permission = await permissionRepository.GetByCodeAsync(permissionCode, cancellationToken);
        if (permission is null || !permission.IsActive)
            return TenantAuthorizationDecision.Deny("Tenant permission is unknown or inactive.");

        // 4. Active & unexpired assignments covering the target scope
        var nowUtc = clock.UtcNow;
        var assignments = await assignmentRepository.GetByMembershipIdAsync(request.MembershipId, cancellationToken);
        var effectiveAssignments = assignments
            .Where(a => a.TenantId == request.TenantId &&
                        a.IsEffectiveAt(nowUtc) &&
                        a.Scope.Covers(request.TargetScope, request.TenantId, request.AllowTenantWideInheritance))
            .ToList();

        if (effectiveAssignments.Count == 0)
            return TenantAuthorizationDecision.Deny("No effective Tenant role assignment covers the requested scope.");

        // 5. Role must be Active, assignable to the Tenant, and contain the permission
        var roleIds = effectiveAssignments.Select(a => a.RoleId).Distinct().ToArray();
        var roles = await roleRepository.GetByIdsAsync(roleIds, cancellationToken);
        var validRoleMap = roles
            .Where(r => r.IsActive && r.IsAssignableToTenant(request.TenantId))
            .ToDictionary(r => r.Id);

        foreach (var assignment in effectiveAssignments)
        {
            if (validRoleMap.TryGetValue(assignment.RoleId, out var role) &&
                role.HasPermission(permission.Id))
            {
                return TenantAuthorizationDecision.Allow(assignment.Id);
            }
        }

        return TenantAuthorizationDecision.Deny("Membership does not hold the required permission for the requested scope.");
    }
}
