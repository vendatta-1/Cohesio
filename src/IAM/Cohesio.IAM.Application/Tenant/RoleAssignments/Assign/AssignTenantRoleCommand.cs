using System;
using Cohesio.BuildingBlocks.Application.Messaging;
using Cohesio.IAM.Domain.Tenant.Scopes;

namespace Cohesio.IAM.Application.Tenant.RoleAssignments.Assign;

public sealed record AssignTenantRoleCommand(
    Guid MembershipId,
    Guid RoleId,
    TenantScopeType ScopeType,
    Guid ScopeId,
    DateTimeOffset? EffectiveFromUtc = null,
    DateTimeOffset? EffectiveUntilUtc = null,
    Guid? AssigningMembershipId = null,
    bool ActivateImmediately = true) : ICommand<Guid>;
