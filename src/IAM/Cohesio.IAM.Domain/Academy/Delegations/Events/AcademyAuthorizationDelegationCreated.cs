using System;
using Cohesio.BuildingBlocks.Domain.DomainEvents;
using Cohesio.BuildingBlocks.Domain.Identifiers;
using Cohesio.IAM.Domain.Academy.Memberships;
using Cohesio.IAM.Domain.Academy.Roles;
using Cohesio.IAM.Domain.Academy.Scopes;

namespace Cohesio.IAM.Domain.Academy.Delegations.Events;

/// <summary>
/// Domain event raised when an <see cref="AcademyAuthorizationDelegation"/> is created inside an Academy.
/// </summary>
public sealed record AcademyAuthorizationDelegationCreated(
    AcademyAuthorizationDelegationId DelegationId,
    Guid AcademyId,
    AcademyMembershipId DelegatorMembershipId,
    AcademyMembershipId DelegateMembershipId,
    AcademyRoleId AllowedRoleId,
    AcademyScope Scope,
    ActorReference Actor,
    DateTimeOffset OccurredOnUtc) : DomainEvent(OccurredOnUtc);
