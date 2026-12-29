using System;
using Cohesio.IAM.Domain.Platform.RoleAssignments;
using Cohesio.IAM.Domain.Platform.Scopes;

namespace Cohesio.IAM.Application.Platform.RoleAssignments;

public sealed record PlatformRoleAssignmentDto(
    Guid Id,
    Guid OperatorId,
    Guid RoleId,
    PlatformScopeType ScopeType,
    Guid? ScopeId,
    PlatformRoleAssignmentStatus Status,
    Guid? AssignedByOperatorId,
    Guid? DelegationId,
    DateTimeOffset AssignedAtUtc,
    DateTimeOffset EffectiveFromUtc,
    DateTimeOffset? EffectiveUntilUtc,
    DateTimeOffset? RevokedAtUtc)
{
    public static PlatformRoleAssignmentDto FromEntity(PlatformRoleAssignment entity) =>
        new(
            entity.Id.Value,
            entity.OperatorId.Value,
            entity.RoleId.Value,
            entity.Scope.ScopeType,
            entity.Scope.ScopeId,
            entity.Status,
            entity.AssignedByOperatorId?.Value,
            entity.DelegationId?.Value,
            entity.AssignedAtUtc,
            entity.EffectiveFromUtc,
            entity.EffectiveUntilUtc,
            entity.RevokedAtUtc);
}
