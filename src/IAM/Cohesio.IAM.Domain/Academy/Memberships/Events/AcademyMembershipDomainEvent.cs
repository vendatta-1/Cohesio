using System;
using Cohesio.BuildingBlocks.Domain.DomainEvents;
using Cohesio.BuildingBlocks.Domain.Identifiers;
using Cohesio.IAM.Domain.Academy.Accounts;

namespace Cohesio.IAM.Domain.Academy.Memberships.Events;

public abstract record AcademyMembershipDomainEvent : DomainEvent
{
    protected AcademyMembershipDomainEvent(
        AcademyMembershipId membershipId,
        Guid academyId,
        AcademyAccountId accountId,
        ActorReference actor,
        DateTimeOffset occurredOnUtc)
        : base(occurredOnUtc)
    {
        ArgumentNullException.ThrowIfNull(actor);
        MembershipId = membershipId;
        AcademyId = academyId;
        AccountId = accountId;
        Actor = actor;
    }

    public AcademyMembershipId MembershipId { get; }
    public Guid AcademyId { get; }
    public AcademyAccountId AccountId { get; }
    public ActorReference Actor { get; }
}
