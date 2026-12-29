using System;
using Cohesio.BuildingBlocks.Domain.DomainEvents;
using Cohesio.BuildingBlocks.Domain.Identifiers;

namespace Cohesio.IAM.Domain.Academy.Roles.Events;

public sealed record AcademyRoleDeactivated(
    AcademyRoleId RoleId,
    Guid AcademyId,
    ActorReference Actor,
    DateTimeOffset OccurredOnUtc) : DomainEvent(OccurredOnUtc);
