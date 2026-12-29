using System;
using Cohesio.IAM.Domain.Academy.RoleAssignments;
using Cohesio.IAM.Domain.Academy.Scopes;

namespace Cohesio.IAM.Application.Academy.RoleAssignments;

/// <summary>Read-model DTO representing a scoped <see cref="AcademyRoleAssignment"/> across Academy, Branch, or Resource scope.</summary>
public sealed record AcademyRoleAssignmentDto(
    Guid Id,
    Guid AcademyId,
    Guid MembershipId,
    Guid RoleId,
    AcademyScopeType ScopeType,
    Guid ScopeId,
    AcademyRoleAssignmentStatus Status,
    Guid? AssignedByMembershipId,
    Guid? DelegationId,
    DateTimeOffset AssignedAtUtc,
    DateTimeOffset EffectiveFromUtc,
    DateTimeOffset? EffectiveUntilUtc,
    DateTimeOffset? RevokedAtUtc)
{
    /// <summary>Maps an <see cref="AcademyRoleAssignment"/> domain aggregate to its presentation DTO.</summary>
    public static AcademyRoleAssignmentDto FromEntity(AcademyRoleAssignment entity) =>
        new(
            entity.Id.Value,
            entity.AcademyId,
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
