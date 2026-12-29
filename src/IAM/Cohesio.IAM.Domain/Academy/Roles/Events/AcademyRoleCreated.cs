using System;
using Cohesio.BuildingBlocks.Domain.DomainEvents;
using Cohesio.BuildingBlocks.Domain.Identifiers;

namespace Cohesio.IAM.Domain.Academy.Roles.Events;

public sealed record AcademyRoleCreated(
    AcademyRoleId RoleId,
    Guid AcademyId,
    AcademyRoleCode Code,
    bool IsSystemRole,
    bool IsProtected,
    ActorReference Actor,
    DateTimeOffset OccurredOnUtc) : DomainEvent(OccurredOnUtc);
