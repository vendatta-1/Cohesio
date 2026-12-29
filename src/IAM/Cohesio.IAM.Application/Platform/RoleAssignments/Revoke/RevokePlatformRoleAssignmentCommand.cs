using System;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.IAM.Application.Platform.RoleAssignments.Revoke;

public sealed record RevokePlatformRoleAssignmentCommand(
    Guid AssignmentId,
    Guid? RevokedByOperatorId = null,
    string? Reason = null) : ICommand;
