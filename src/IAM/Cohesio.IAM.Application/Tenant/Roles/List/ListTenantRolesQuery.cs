using System;
using System.Collections.Generic;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.IAM.Application.Tenant.Roles.List;

/// <summary>Lists Tenant roles (system-wide + custom roles for the target Tenant).</summary>
public sealed record ListTenantRolesQuery(Guid? TenantId = null) : IQuery<IReadOnlyList<TenantRoleDto>>;
