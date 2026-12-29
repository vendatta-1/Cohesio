using System;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.IAM.Application.Tenant.Roles.GetById;

/// <summary>Query retrieving a single <see cref="TenantRoleDto"/> by its unique identifier.</summary>
public sealed record GetTenantRoleByIdQuery(Guid RoleId) : IQuery<TenantRoleDto>;
