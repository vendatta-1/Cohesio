using System;
using Cohesio.BuildingBlocks.Domain.DomainEvents;
using Cohesio.BuildingBlocks.Domain.Identifiers;
using Cohesio.IAM.Domain.Academy.Memberships;

namespace Cohesio.IAM.Domain.Academy.Delegations.Events;

/// <summary>
/// Domain event raised when an <see cref="AcademyAuthorizationDelegation"/> is permanently revoked.
/// </summary>
public sealed record AcademyAuthorizationDelegationRevoked(
    AcademyAuthorizationDelegationId DelegationId,
    Guid AcademyId,
    AcademyMembershipId DelegateMembershipId,
    ActorReference Actor,
    DateTimeOffset OccurredOnUtc) : DomainEvent(OccurredOnUtc);
