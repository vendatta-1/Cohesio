using System;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.IAM.Application.Platform.RoleAssignments.Reactivate;

public sealed record ReactivatePlatformRoleAssignmentCommand(Guid AssignmentId) : ICommand;
