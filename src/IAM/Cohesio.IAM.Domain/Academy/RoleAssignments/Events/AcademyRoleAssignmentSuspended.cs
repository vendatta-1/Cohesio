using System;
using Cohesio.BuildingBlocks.Domain.Identifiers;
using Cohesio.IAM.Domain.Academy.Memberships;

namespace Cohesio.IAM.Domain.Academy.RoleAssignments.Events;

/// <summary>
/// Domain event raised when an active <see cref="AcademyRoleAssignment"/> is temporarily suspended.
/// </summary>
public sealed record AcademyRoleAssignmentSuspended(
    AcademyRoleAssignmentId AssignmentId,
    Guid AcademyId,
    AcademyMembershipId MembershipId,
    ActorReference Actor,
    DateTimeOffset OccurredOnUtc) : AcademyRoleAssignmentDomainEvent(AssignmentId, AcademyId, MembershipId, Actor, OccurredOnUtc);
