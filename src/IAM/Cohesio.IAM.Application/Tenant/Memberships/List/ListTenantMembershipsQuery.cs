using System;
using System.Collections.Generic;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.IAM.Application.Tenant.Memberships.List;

/// <summary>Lists Tenant memberships optionally scoped to a specific Tenant.</summary>
public sealed record ListTenantMembershipsQuery(Guid? TenantId = null) : IQuery<IReadOnlyList<TenantMembershipDto>>;
