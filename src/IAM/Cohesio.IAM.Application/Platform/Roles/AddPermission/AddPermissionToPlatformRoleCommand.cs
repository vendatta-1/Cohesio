using System;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.IAM.Application.Platform.Roles.AddPermission;

public sealed record AddPermissionToPlatformRoleCommand(
    Guid RoleId,
    string PermissionCode,
    Guid? AssignedByOperatorId = null) : ICommand;
