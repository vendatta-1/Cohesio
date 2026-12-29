using System;
using Cohesio.BuildingBlocks.Domain.DomainEvents;
using Cohesio.BuildingBlocks.Domain.Identifiers;

namespace Cohesio.IAM.Domain.Platform.Operators.Events;

public abstract record PlatformOperatorDomainEvent : DomainEvent
{
    protected PlatformOperatorDomainEvent(
        PlatformOperatorId operatorId,
        ActorReference actor,
        DateTimeOffset occurredOnUtc)
        : base(occurredOnUtc)
    {
        ArgumentNullException.ThrowIfNull(actor);
        if (operatorId.IsEmpty)
            throw new ArgumentException("Platform operator ID cannot be empty.", nameof(operatorId));

        OperatorId = operatorId;
        Actor = actor;
    }

    public PlatformOperatorId OperatorId { get; }
    public ActorReference Actor { get; }
}
