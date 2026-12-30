using System.Collections.Generic;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.IAM.Application.Tenant.Permissions;

/// <summary>Lists all registered Tenant IAM permissions.</summary>
public sealed record ListTenantPermissionsQuery : IQuery<IReadOnlyList<TenantPermissionDto>>;
