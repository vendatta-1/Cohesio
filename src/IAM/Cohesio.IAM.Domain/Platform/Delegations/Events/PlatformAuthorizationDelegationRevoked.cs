using System;
using Cohesio.BuildingBlocks.Domain.DomainEvents;
using Cohesio.BuildingBlocks.Domain.Identifiers;
using Cohesio.IAM.Domain.Platform.Operators;

namespace Cohesio.IAM.Domain.Platform.Delegations.Events;

public sealed record PlatformAuthorizationDelegationRevoked(
    PlatformAuthorizationDelegationId DelegationId,
    PlatformOperatorId DelegateOperatorId,
    ActorReference Actor,
    DateTimeOffset OccurredOnUtc) : DomainEvent(OccurredOnUtc);
