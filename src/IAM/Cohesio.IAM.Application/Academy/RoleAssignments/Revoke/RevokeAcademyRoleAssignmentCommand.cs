using System;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.IAM.Application.Academy.RoleAssignments.Revoke;

/// <summary>Command permanently revoking an <see cref="Cohesio.IAM.Domain.Academy.RoleAssignments.AcademyRoleAssignment"/>.</summary>
public sealed record RevokeAcademyRoleAssignmentCommand(Guid AcademyId, Guid AssignmentId, string? Reason = null) : ICommand;
