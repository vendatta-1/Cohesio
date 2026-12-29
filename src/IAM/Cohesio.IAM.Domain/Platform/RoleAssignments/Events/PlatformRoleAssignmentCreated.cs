using System;
using Cohesio.BuildingBlocks.Domain.Identifiers;
using Cohesio.IAM.Domain.Platform.Operators;
using Cohesio.IAM.Domain.Platform.Roles;
using Cohesio.IAM.Domain.Platform.Scopes;

namespace Cohesio.IAM.Domain.Platform.RoleAssignments.Events;

public sealed record PlatformRoleAssignmentCreated(
    PlatformRoleAssignmentId AssignmentId,
    PlatformOperatorId OperatorId,
    PlatformRoleId RoleId,
    PlatformScope Scope,
    ActorReference Actor,
    DateTimeOffset OccurredOnUtc) : PlatformRoleAssignmentDomainEvent(AssignmentId, OperatorId, Actor, OccurredOnUtc);
