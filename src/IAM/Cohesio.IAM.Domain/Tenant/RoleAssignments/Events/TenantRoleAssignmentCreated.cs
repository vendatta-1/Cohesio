using System;
using Cohesio.BuildingBlocks.Domain.Identifiers;
using Cohesio.IAM.Domain.Tenant.Memberships;
using Cohesio.IAM.Domain.Tenant.Roles;
using Cohesio.IAM.Domain.Tenant.Scopes;

namespace Cohesio.IAM.Domain.Tenant.RoleAssignments.Events;

public sealed record TenantRoleAssignmentCreated(
    TenantRoleAssignmentId AssignmentId,
    TenantMembershipId MembershipId,
    Guid TenantId,
    TenantRoleId RoleId,
    TenantScope Scope,
    ActorReference Actor,
    DateTimeOffset OccurredOnUtc) : TenantRoleAssignmentDomainEvent(AssignmentId, MembershipId, TenantId, Actor, OccurredOnUtc);
