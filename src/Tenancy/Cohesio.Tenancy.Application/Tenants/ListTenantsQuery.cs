using System.Collections.Generic;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.Tenancy.Application.Tenants;

/// <summary>Query to list customer Tenants.</summary>
public sealed record ListTenantsQuery : IQuery<IReadOnlyList<TenantDto>>;
