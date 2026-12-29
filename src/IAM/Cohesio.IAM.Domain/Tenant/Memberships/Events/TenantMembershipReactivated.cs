using System;
using Cohesio.BuildingBlocks.Domain.Identifiers;
using Cohesio.IAM.Domain.Tenant.Accounts;

namespace Cohesio.IAM.Domain.Tenant.Memberships.Events;

public sealed record TenantMembershipReactivated(
    TenantMembershipId MembershipId,
    TenantAccountId AccountId,
    Guid TenantId,
    ActorReference Actor,
    DateTimeOffset OccurredOnUtc) : TenantMembershipDomainEvent(MembershipId, AccountId, TenantId, Actor, OccurredOnUtc);
