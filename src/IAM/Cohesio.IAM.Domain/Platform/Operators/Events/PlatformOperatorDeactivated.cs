using System;
using Cohesio.BuildingBlocks.Domain.Identifiers;

namespace Cohesio.IAM.Domain.Platform.Operators.Events;

public sealed record PlatformOperatorDeactivated(
    PlatformOperatorId OperatorId,
    ActorReference Actor,
    DateTimeOffset OccurredOnUtc) : PlatformOperatorDomainEvent(OperatorId, Actor, OccurredOnUtc);
