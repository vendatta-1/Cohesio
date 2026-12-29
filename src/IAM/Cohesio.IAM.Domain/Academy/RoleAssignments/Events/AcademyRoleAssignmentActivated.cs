using System;
using Cohesio.BuildingBlocks.Domain.Identifiers;
using Cohesio.IAM.Domain.Academy.Memberships;

namespace Cohesio.IAM.Domain.Academy.RoleAssignments.Events;

/// <summary>
/// Domain event raised when an <see cref="AcademyRoleAssignment"/> becomes active for authorization.
/// </summary>
public sealed record AcademyRoleAssignmentActivated(
    AcademyRoleAssignmentId AssignmentId,
    Guid AcademyId,
    AcademyMembershipId MembershipId,
    ActorReference Actor,
    DateTimeOffset OccurredOnUtc) : AcademyRoleAssignmentDomainEvent(AssignmentId, AcademyId, MembershipId, Actor, OccurredOnUtc);
