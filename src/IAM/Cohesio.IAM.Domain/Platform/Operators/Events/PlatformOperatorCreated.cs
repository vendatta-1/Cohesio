using System;
using Cohesio.BuildingBlocks.Domain.Identifiers;

namespace Cohesio.IAM.Domain.Platform.Operators.Events;

public sealed record PlatformOperatorCreated : PlatformOperatorDomainEvent
{
    public PlatformOperatorCreated(
        PlatformOperatorId operatorId,
        PlatformIdentityUserId identityUserId,
        ActorReference actor,
        DateTimeOffset occurredOnUtc)
        : base(operatorId, actor, occurredOnUtc)
    {
        if (identityUserId.IsEmpty)
            throw new ArgumentException("Platform Identity user ID cannot be empty.", nameof(identityUserId));

        IdentityUserId = identityUserId;
    }

    public PlatformIdentityUserId IdentityUserId { get; }
}
