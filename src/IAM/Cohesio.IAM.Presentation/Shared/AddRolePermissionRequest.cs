using System;

namespace Cohesio.IAM.Presentation.Shared;

/// <summary>
/// Request payload for attaching a registered permission code to a role.
/// </summary>
/// <param name="PermissionCode">Stable permission identifier from the context's authorization catalog.</param>
/// <param name="AssignedByOperatorId">Optional operator identifier recorded in Platform role-permission audit metadata.</param>
public sealed record AddRolePermissionRequest(string PermissionCode, Guid? AssignedByOperatorId = null);
