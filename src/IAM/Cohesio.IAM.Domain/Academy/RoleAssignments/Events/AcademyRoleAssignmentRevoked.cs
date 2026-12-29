using System;
using Cohesio.BuildingBlocks.Domain.Identifiers;
using Cohesio.IAM.Domain.Academy.Memberships;

namespace Cohesio.IAM.Domain.Academy.RoleAssignments.Events;

/// <summary>
/// Domain event raised when an <see cref="AcademyRoleAssignment"/> is permanently revoked.
/// </summary>
public sealed record AcademyRoleAssignmentRevoked(
    AcademyRoleAssignmentId AssignmentId,
    Guid AcademyId,
    AcademyMembershipId MembershipId,
    ActorReference Actor,
    DateTimeOffset OccurredOnUtc) : AcademyRoleAssignmentDomainEvent(AssignmentId, AcademyId, MembershipId, Actor, OccurredOnUtc);
