using System;
using System.Collections.Generic;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.IAM.Application.Tenant.Authentication;

/// <summary>
/// Query returning all active Tenant Administrators holding the system-defined <c>tenant_admin</c> role
/// for a specified Tenant, authorized for Platform governance actors.
/// </summary>
public sealed record ListTenantAdministratorsQuery(Guid TenantId)
    : IQuery<IReadOnlyList<TenantAdministratorDto>>;
