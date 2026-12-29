using System;
using Cohesio.BuildingBlocks.Domain.DomainEvents;
using Cohesio.BuildingBlocks.Domain.Identifiers;
using Cohesio.IAM.Domain.Tenant.Memberships;

namespace Cohesio.IAM.Domain.Tenant.RoleAssignments.Events;

public abstract record TenantRoleAssignmentDomainEvent : DomainEvent
{
    protected TenantRoleAssignmentDomainEvent(
        TenantRoleAssignmentId assignmentId,
        TenantMembershipId membershipId,
        Guid tenantId,
        ActorReference actor,
        DateTimeOffset occurredOnUtc)
        : base(occurredOnUtc)
    {
        ArgumentNullException.ThrowIfNull(actor);
        AssignmentId = assignmentId;
        MembershipId = membershipId;
        TenantId = tenantId;
        Actor = actor;
    }

    public TenantRoleAssignmentId AssignmentId { get; }
    public TenantMembershipId MembershipId { get; }
    public Guid TenantId { get; }
    public ActorReference Actor { get; }
}
