using System;
using Cohesio.BuildingBlocks.Domain.DomainEvents;
using Cohesio.BuildingBlocks.Domain.Identifiers;

namespace Cohesio.IAM.Domain.Academy.Accounts.Events;

public abstract record AcademyAccountDomainEvent : DomainEvent
{
    protected AcademyAccountDomainEvent(
        AcademyAccountId accountId,
        Guid academyId,
        ActorReference actor,
        DateTimeOffset occurredOnUtc)
        : base(occurredOnUtc)
    {
        ArgumentNullException.ThrowIfNull(actor);
        AccountId = accountId;
        AcademyId = academyId;
        Actor = actor;
    }

    public AcademyAccountId AccountId { get; }
    public Guid AcademyId { get; }
    public ActorReference Actor { get; }
}
