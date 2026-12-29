using System;
using Cohesio.BuildingBlocks.Domain.Identifiers;
using Cohesio.IAM.Domain.Platform.Permissions;

namespace Cohesio.IAM.Domain.Platform.Roles.Events;

public sealed record PlatformRolePermissionAdded(
    PlatformRoleId RoleId,
    PlatformPermissionId PermissionId,
    PlatformPermissionCode PermissionCode,
    ActorReference Actor,
    DateTimeOffset OccurredOnUtc) : PlatformRoleDomainEvent(RoleId, Actor, OccurredOnUtc);
