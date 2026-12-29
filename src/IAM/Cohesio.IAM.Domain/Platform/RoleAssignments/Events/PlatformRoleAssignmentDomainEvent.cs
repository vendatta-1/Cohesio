using System;
using Cohesio.BuildingBlocks.Domain.DomainEvents;
using Cohesio.BuildingBlocks.Domain.Identifiers;
using Cohesio.IAM.Domain.Platform.Operators;

namespace Cohesio.IAM.Domain.Platform.RoleAssignments.Events;

public abstract record PlatformRoleAssignmentDomainEvent : DomainEvent
{
    protected PlatformRoleAssignmentDomainEvent(
        PlatformRoleAssignmentId assignmentId,
        PlatformOperatorId operatorId,
        ActorReference actor,
        DateTimeOffset occurredOnUtc)
        : base(occurredOnUtc)
    {
        ArgumentNullException.ThrowIfNull(actor);
        AssignmentId = assignmentId;
        OperatorId = operatorId;
        Actor = actor;
    }

    public PlatformRoleAssignmentId AssignmentId { get; }
    public PlatformOperatorId OperatorId { get; }
    public ActorReference Actor { get; }
}
