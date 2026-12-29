using System;
using Cohesio.BuildingBlocks.Domain.Identifiers;
using Cohesio.IAM.Domain.Platform.Operators;

namespace Cohesio.IAM.Domain.Platform.RoleAssignments.Events;

public sealed record PlatformRoleAssignmentReactivated(
    PlatformRoleAssignmentId AssignmentId,
    PlatformOperatorId OperatorId,
    ActorReference Actor,
    DateTimeOffset OccurredOnUtc) : PlatformRoleAssignmentDomainEvent(AssignmentId, OperatorId, Actor, OccurredOnUtc);
