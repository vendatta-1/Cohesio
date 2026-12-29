using System;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.IAM.Application.Tenant.Memberships.GetById;

/// <summary>
/// Query retrieving a single <see cref="TenantMembershipDto"/> by its unique identifier.
/// </summary>
/// <param name="MembershipId">The unique identifier of the Tenant membership.</param>
public sealed record GetTenantMembershipByIdQuery(Guid MembershipId) : IQuery<TenantMembershipDto>;
