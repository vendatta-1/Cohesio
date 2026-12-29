using System;
using Cohesio.BuildingBlocks.Domain.Identifiers;
using Cohesio.IAM.Domain.Tenant.Memberships;

namespace Cohesio.IAM.Domain.Tenant.RoleAssignments.Events;

public sealed record TenantRoleAssignmentSuspended(
    TenantRoleAssignmentId AssignmentId,
    TenantMembershipId MembershipId,
    Guid TenantId,
    ActorReference Actor,
    DateTimeOffset OccurredOnUtc) : TenantRoleAssignmentDomainEvent(AssignmentId, MembershipId, TenantId, Actor, OccurredOnUtc);
