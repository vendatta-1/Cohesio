using System;
using Cohesio.BuildingBlocks.Domain.DomainEvents;
using Cohesio.BuildingBlocks.Domain.Identifiers;
using Cohesio.IAM.Domain.Tenant.Memberships;

namespace Cohesio.IAM.Domain.Tenant.Delegations.Events;

public sealed record TenantAuthorizationDelegationRevoked(
    TenantAuthorizationDelegationId DelegationId,
    Guid TenantId,
    TenantMembershipId DelegateMembershipId,
    ActorReference Actor,
    DateTimeOffset OccurredOnUtc) : DomainEvent(OccurredOnUtc);
