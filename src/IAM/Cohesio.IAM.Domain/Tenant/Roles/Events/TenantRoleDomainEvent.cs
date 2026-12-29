using System;
using Cohesio.BuildingBlocks.Domain.DomainEvents;
using Cohesio.BuildingBlocks.Domain.Identifiers;

namespace Cohesio.IAM.Domain.Tenant.Roles.Events;

public abstract record TenantRoleDomainEvent : DomainEvent
{
    protected TenantRoleDomainEvent(TenantRoleId roleId, Guid? tenantId, ActorReference actor, DateTimeOffset occurredOnUtc)
        : base(occurredOnUtc)
    {
        ArgumentNullException.ThrowIfNull(actor);
        RoleId = roleId;
        TenantId = tenantId;
        Actor = actor;
    }

    public TenantRoleId RoleId { get; }
    public Guid? TenantId { get; }
    public ActorReference Actor { get; }
}
