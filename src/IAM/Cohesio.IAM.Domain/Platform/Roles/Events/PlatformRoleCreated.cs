using System;
using Cohesio.BuildingBlocks.Domain.Identifiers;

namespace Cohesio.IAM.Domain.Platform.Roles.Events;

public sealed record PlatformRoleCreated(
    PlatformRoleId RoleId,
    PlatformRoleCode Code,
    bool IsSystemDefined,
    ActorReference Actor,
    DateTimeOffset OccurredOnUtc) : PlatformRoleDomainEvent(RoleId, Actor, OccurredOnUtc);
