using System;
using Cohesio.BuildingBlocks.Domain.DomainEvents;
using Cohesio.BuildingBlocks.Domain.Identifiers;
using Cohesio.IAM.Domain.Tenant.Memberships;
using Cohesio.IAM.Domain.Tenant.Roles;
using Cohesio.IAM.Domain.Tenant.Scopes;

namespace Cohesio.IAM.Domain.Tenant.Delegations.Events;

public sealed record TenantAuthorizationDelegationGranted(
    TenantAuthorizationDelegationId DelegationId,
    Guid TenantId,
    TenantMembershipId GrantingMembershipId,
    TenantMembershipId DelegateMembershipId,
    TenantRoleId AllowedRoleId,
    TenantScope Scope,
    ActorReference Actor,
    DateTimeOffset OccurredOnUtc) : DomainEvent(OccurredOnUtc);
