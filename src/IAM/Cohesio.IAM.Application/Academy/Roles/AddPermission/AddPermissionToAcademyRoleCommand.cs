using System;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.IAM.Application.Academy.Roles.AddPermission;

/// <summary>Command attaching a registered Academy permission to an eligible Academy role.</summary>
public sealed record AddPermissionToAcademyRoleCommand(Guid AcademyId, Guid RoleId, string PermissionCode) : ICommand;
