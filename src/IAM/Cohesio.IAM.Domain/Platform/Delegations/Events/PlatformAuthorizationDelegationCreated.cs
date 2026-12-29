using System;
using Cohesio.BuildingBlocks.Domain.DomainEvents;
using Cohesio.BuildingBlocks.Domain.Identifiers;
using Cohesio.IAM.Domain.Platform.Operators;
using Cohesio.IAM.Domain.Platform.Roles;
using Cohesio.IAM.Domain.Platform.Scopes;

namespace Cohesio.IAM.Domain.Platform.Delegations.Events;

public sealed record PlatformAuthorizationDelegationCreated(
    PlatformAuthorizationDelegationId DelegationId,
    PlatformOperatorId DelegatorOperatorId,
    PlatformOperatorId DelegateOperatorId,
    PlatformRoleId AllowedRoleId,
    PlatformScope Scope,
    ActorReference Actor,
    DateTimeOffset OccurredOnUtc) : DomainEvent(OccurredOnUtc);
