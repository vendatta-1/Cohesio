using System;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.IAM.Application.Academy.Roles.RemovePermission;

/// <summary>Removes a registered permission from an Academy role.</summary>
public sealed record RemovePermissionFromAcademyRoleCommand(
    Guid AcademyId,
    Guid RoleId,
    Guid PermissionId) : ICommand;
