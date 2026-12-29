using System;
using Cohesio.BuildingBlocks.Domain.Identifiers;
using Cohesio.IAM.Domain.Academy.Memberships;
using Cohesio.IAM.Domain.Academy.Roles;
using Cohesio.IAM.Domain.Academy.Scopes;

namespace Cohesio.IAM.Domain.Academy.RoleAssignments.Events;

/// <summary>
/// Domain event raised when a new scoped <see cref="AcademyRoleAssignment"/> is created inside an Academy.
/// </summary>
public sealed record AcademyRoleAssignmentCreated(
    AcademyRoleAssignmentId AssignmentId,
    Guid AcademyId,
    AcademyMembershipId MembershipId,
    AcademyRoleId RoleId,
    AcademyScope Scope,
    ActorReference Actor,
    DateTimeOffset OccurredOnUtc) : AcademyRoleAssignmentDomainEvent(AssignmentId, AcademyId, MembershipId, Actor, OccurredOnUtc);
