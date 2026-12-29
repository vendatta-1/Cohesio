using System;
using Cohesio.BuildingBlocks.Domain.DomainEvents;
using Cohesio.BuildingBlocks.Domain.Identifiers;

namespace Cohesio.IAM.Domain.Tenant.Accounts.Events;

public abstract record TenantAccountDomainEvent : DomainEvent
{
    protected TenantAccountDomainEvent(
        TenantAccountId accountId,
        ActorReference actor,
        DateTimeOffset occurredOnUtc)
        : base(occurredOnUtc)
    {
        ArgumentNullException.ThrowIfNull(actor);
        if (accountId.IsEmpty)
            throw new ArgumentException("Tenant account ID cannot be empty.", nameof(accountId));

        AccountId = accountId;
        Actor = actor;
    }

    public TenantAccountId AccountId { get; }
    public ActorReference Actor { get; }
}
