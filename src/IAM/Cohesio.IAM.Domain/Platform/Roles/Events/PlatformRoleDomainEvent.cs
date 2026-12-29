using System;
using Cohesio.BuildingBlocks.Domain.DomainEvents;
using Cohesio.BuildingBlocks.Domain.Identifiers;

namespace Cohesio.IAM.Domain.Platform.Roles.Events;

public abstract record PlatformRoleDomainEvent : DomainEvent
{
    protected PlatformRoleDomainEvent(PlatformRoleId roleId, ActorReference actor, DateTimeOffset occurredOnUtc)
        : base(occurredOnUtc)
    {
        ArgumentNullException.ThrowIfNull(actor);
        if (roleId.IsEmpty)
            throw new ArgumentException("Platform role ID cannot be empty.", nameof(roleId));

        RoleId = roleId;
        Actor = actor;
    }

    public PlatformRoleId RoleId { get; }
    public ActorReference Actor { get; }
}
