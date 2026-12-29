using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Time;
using Cohesio.IAM.Application.Platform.Abstractions;
using Cohesio.IAM.Domain.Platform.Permissions;

namespace Cohesio.IAM.Application.Platform.Authorization;

public sealed class PlatformAuthorizationService(
    IPlatformOperatorRepository operatorRepository,
    IPlatformPermissionRepository permissionRepository,
    IPlatformRoleAssignmentRepository assignmentRepository,
    IPlatformRoleRepository roleRepository,
    IClock clock) : IPlatformAuthorizationService
{
    public async Task<PlatformAuthorizationDecision> AuthorizeAsync(
        PlatformAuthorizationRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.OperatorId.IsEmpty || string.IsNullOrWhiteSpace(request.PermissionCode) || request.TargetScope is null)
            return PlatformAuthorizationDecision.Deny("Invalid authorization request.");

        PlatformPermissionCode permissionCode;
        try
        {
            permissionCode = new PlatformPermissionCode(request.PermissionCode);
        }
        catch
        {
            return PlatformAuthorizationDecision.Deny("Unknown or invalid permission code.");
        }

        var platformOperator = await operatorRepository.GetByIdAsync(request.OperatorId, cancellationToken);
        if (platformOperator is null || !platformOperator.IsEligibleForAuthorization)
            return PlatformAuthorizationDecision.Deny("Platform operator does not exist or is not active.");

        var permission = await permissionRepository.GetByCodeAsync(permissionCode, cancellationToken);
        if (permission is null || !permission.IsActive)
            return PlatformAuthorizationDecision.Deny("Permission is unknown or deprecated.");

        var nowUtc = clock.UtcNow;
        var assignments = await assignmentRepository.GetByOperatorIdAsync(request.OperatorId, cancellationToken);
        var effectiveAssignments = assignments
            .Where(a => a.IsEffectiveAt(nowUtc) && a.Scope.Covers(request.TargetScope, request.AllowPlatformWideInheritance))
            .ToList();

        if (effectiveAssignments.Count == 0)
            return PlatformAuthorizationDecision.Deny("No effective role assignment covers the requested scope.");

        var roleIds = effectiveAssignments.Select(a => a.RoleId).Distinct().ToArray();
        var roles = await roleRepository.GetByIdsAsync(roleIds, cancellationToken);
        var activeRoleMap = roles
            .Where(r => r.IsActive)
            .ToDictionary(r => r.Id);

        foreach (var assignment in effectiveAssignments)
        {
            if (activeRoleMap.TryGetValue(assignment.RoleId, out var role) &&
                role.HasPermission(permission.Id))
            {
                return PlatformAuthorizationDecision.Allow(assignment.Id);
            }
        }

        return PlatformAuthorizationDecision.Deny("Operator does not hold the required permission for the requested scope.");
    }
}
