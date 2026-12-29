using System;
using Cohesio.BuildingBlocks.Domain.Identifiers;
using Cohesio.IAM.Domain.Platform.Permissions;

namespace Cohesio.IAM.Domain.Platform.Roles.Events;

public sealed record PlatformRolePermissionRemoved(
    PlatformRoleId RoleId,
    PlatformPermissionId PermissionId,
    ActorReference Actor,
    DateTimeOffset OccurredOnUtc) : PlatformRoleDomainEvent(RoleId, Actor, OccurredOnUtc);
