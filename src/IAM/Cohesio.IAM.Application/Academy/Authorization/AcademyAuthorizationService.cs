using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Time;
using Cohesio.IAM.Application.Academy.Abstractions;
using Cohesio.IAM.Domain.Academy.Permissions;
using Cohesio.IAM.Domain.Academy.Scopes;

namespace Cohesio.IAM.Application.Academy.Authorization;

/// <summary>
/// Evaluates Academy IAM authorization fail-closed using authoritative server-side Account, Membership,
/// Branch ownership, Role Assignment, Role, Permission, and UTC expiration state (ADR-0022 §5).
/// </summary>
public sealed class AcademyAuthorizationService(
    IAcademyAccountRepository accountRepository,
    IAcademyMembershipRepository membershipRepository,
    IAcademyPermissionRepository permissionRepository,
    IAcademyRoleAssignmentRepository assignmentRepository,
    IAcademyRoleRepository roleRepository,
    IAcademyBranchValidator branchValidator,
    IClock clock) : IAcademyAuthorizationService
{
    /// <summary>Executes the complete Academy and Branch authorization evaluation sequence.</summary>
    public async Task<AcademyAuthorizationDecision> AuthorizeAsync(
        AcademyAuthorizationRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.AcademyId == Guid.Empty ||
            request.AccountId.IsEmpty ||
            request.MembershipId.IsEmpty ||
            string.IsNullOrWhiteSpace(request.PermissionCode) ||
            request.TargetScope is null)
        {
            return AcademyAuthorizationDecision.Deny("Invalid Academy authorization request.");
        }

        AcademyPermissionCode permissionCode;
        try
        {
            permissionCode = new AcademyPermissionCode(request.PermissionCode);
        }
        catch
        {
            return AcademyAuthorizationDecision.Deny("Unknown or invalid Academy permission code.");
        }

        // 1. Validate Branch ownership when targeting Branch scope (ADR-0022 §4.2)
        if (request.TargetScope.ScopeType == AcademyScopeType.Branch)
        {
            var branchValid = await branchValidator.BranchBelongsToAcademyAsync(
                request.AcademyId,
                request.TargetScope.ScopeId,
                cancellationToken);

            if (!branchValid)
                return AcademyAuthorizationDecision.Deny("Target branch does not belong to the resolved Academy.");
        }
        else if (request.TargetScope.ScopeType == AcademyScopeType.Academy &&
                 request.TargetScope.ScopeId != request.AcademyId)
        {
            return AcademyAuthorizationDecision.Deny("Cross-Academy access is denied.");
        }

        // 2. Verify active Academy account belonging to this Academy
        var account = await accountRepository.GetByIdAsync(request.AccountId, cancellationToken);
        if (account is null ||
            account.AcademyId != request.AcademyId ||
            !account.IsEligibleForAuthentication)
        {
            return AcademyAuthorizationDecision.Deny("Academy account does not exist, belongs to another Academy, or is not active.");
        }

        // 3. Verify active Academy membership belonging to this Account and Academy
        var membership = await membershipRepository.GetByIdAsync(request.MembershipId, cancellationToken);
        if (membership is null ||
            membership.AcademyId != request.AcademyId ||
            membership.AcademyAccountId != request.AccountId ||
            !membership.IsEligibleForAuthorization)
        {
            return AcademyAuthorizationDecision.Deny("Academy membership is invalid, mismatched, or not active.");
        }

        // 4. Verify registered active permission
        var permission = await permissionRepository.GetByCodeAsync(permissionCode, cancellationToken);
        if (permission is null || !permission.IsActive)
            return AcademyAuthorizationDecision.Deny("Academy permission is unknown or inactive.");

        // 5. Evaluate active, unexpired role assignments covering the requested Academy/Branch/Resource scope
        var nowUtc = clock.UtcNow;
        var assignments = await assignmentRepository.GetByMembershipIdAsync(request.MembershipId, cancellationToken);
        var effectiveAssignments = assignments
            .Where(a => a.AcademyId == request.AcademyId &&
                        a.IsEffectiveAt(nowUtc) &&
                        a.Scope.Covers(request.TargetScope, request.AcademyId, request.AllowAcademyWideInheritance))
            .ToList();

        if (effectiveAssignments.Count == 0)
            return AcademyAuthorizationDecision.Deny("No effective Academy role assignment covers the requested scope.");

        // 6. Verify active role containing the required permission
        var roleIds = effectiveAssignments.Select(a => a.RoleId).Distinct().ToArray();
        var roles = await roleRepository.GetByIdsAsync(roleIds, cancellationToken);
        var activeRoleMap = roles
            .Where(r => r.AcademyId == request.AcademyId && r.IsActive)
            .ToDictionary(r => r.Id);

        foreach (var assignment in effectiveAssignments)
        {
            if (activeRoleMap.TryGetValue(assignment.RoleId, out var role) &&
                role.HasPermission(permission.Id))
            {
                return AcademyAuthorizationDecision.Allow(assignment.Id);
            }
        }

        return AcademyAuthorizationDecision.Deny("Membership does not hold the required permission for the requested scope.");
    }
}
