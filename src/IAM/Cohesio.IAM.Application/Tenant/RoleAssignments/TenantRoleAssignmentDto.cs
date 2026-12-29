using System;
using Cohesio.IAM.Domain.Tenant.RoleAssignments;
using Cohesio.IAM.Domain.Tenant.Scopes;

namespace Cohesio.IAM.Application.Tenant.RoleAssignments;

/// <summary>Read-model DTO representing a scoped <see cref="TenantRoleAssignment"/>.</summary>
public sealed record TenantRoleAssignmentDto(
    Guid Id,
    Guid TenantId,
    Guid MembershipId,
    Guid RoleId,
    TenantScopeType ScopeType,
    Guid ScopeId,
    TenantRoleAssignmentStatus Status,
    Guid? AssignedByMembershipId,
    Guid? DelegationId,
    DateTimeOffset AssignedAtUtc,
    DateTimeOffset EffectiveFromUtc,
    DateTimeOffset? EffectiveUntilUtc,
    DateTimeOffset? RevokedAtUtc)
{
    /// <summary>Maps a domain <see cref="TenantRoleAssignment"/> to its read DTO.</summary>
    public static TenantRoleAssignmentDto FromEntity(TenantRoleAssignment entity) =>
        new(
            entity.Id.Value,
            entity.TenantId,
            entity.MembershipId.Value,
            entity.RoleId.Value,
            entity.Scope.ScopeType,
            entity.Scope.ScopeId,
            entity.Status,
            entity.AssignedByMembershipId?.Value,
            entity.DelegationId?.Value,
            entity.AssignedAtUtc,
            entity.EffectiveFromUtc,
            entity.EffectiveUntilUtc,
            entity.RevokedAtUtc);
}
