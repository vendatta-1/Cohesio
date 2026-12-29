using System;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.IAM.Application.Platform.RoleAssignments.Suspend;

public sealed record SuspendPlatformRoleAssignmentCommand(Guid AssignmentId) : ICommand;
