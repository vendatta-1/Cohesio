using System;
using Cohesio.BuildingBlocks.Domain.DomainEvents;
using Cohesio.BuildingBlocks.Domain.Identifiers;
using Cohesio.IAM.Domain.Tenant.Accounts;

namespace Cohesio.IAM.Domain.Tenant.Memberships.Events;

public abstract record TenantMembershipDomainEvent : DomainEvent
{
    protected TenantMembershipDomainEvent(
        TenantMembershipId membershipId,
        TenantAccountId accountId,
        Guid tenantId,
        ActorReference actor,
        DateTimeOffset occurredOnUtc)
        : base(occurredOnUtc)
    {
        ArgumentNullException.ThrowIfNull(actor);
        MembershipId = membershipId;
        AccountId = accountId;
        TenantId = tenantId;
        Actor = actor;
    }

    public TenantMembershipId MembershipId { get; }
    public TenantAccountId AccountId { get; }
    public Guid TenantId { get; }
    public ActorReference Actor { get; }
}
