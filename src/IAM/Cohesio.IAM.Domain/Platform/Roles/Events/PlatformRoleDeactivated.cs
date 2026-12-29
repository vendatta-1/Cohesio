using System;
using Cohesio.BuildingBlocks.Domain.Identifiers;

namespace Cohesio.IAM.Domain.Platform.Roles.Events;

public sealed record PlatformRoleDeactivated(
    PlatformRoleId RoleId,
    ActorReference Actor,
    DateTimeOffset OccurredOnUtc) : PlatformRoleDomainEvent(RoleId, Actor, OccurredOnUtc);
