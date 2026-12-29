using System;
using Cohesio.BuildingBlocks.Domain.Identifiers;

namespace Cohesio.IAM.Domain.Tenant.Roles.Events;

public sealed record TenantRoleCreated(
    TenantRoleId RoleId,
    Guid? TenantId,
    TenantRoleCode Code,
    TenantRoleOrigin Origin,
    ActorReference Actor,
    DateTimeOffset OccurredOnUtc) : TenantRoleDomainEvent(RoleId, TenantId, Actor, OccurredOnUtc);
