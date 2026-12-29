using System;
using Cohesio.BuildingBlocks.Domain.Identifiers;

namespace Cohesio.IAM.Domain.Tenant.Roles.Events;

public sealed record TenantRoleDeactivated(
    TenantRoleId RoleId,
    Guid? TenantId,
    ActorReference Actor,
    DateTimeOffset OccurredOnUtc) : TenantRoleDomainEvent(RoleId, TenantId, Actor, OccurredOnUtc);
