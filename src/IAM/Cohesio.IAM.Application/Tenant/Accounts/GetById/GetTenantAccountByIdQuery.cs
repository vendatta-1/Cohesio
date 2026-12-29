using System;
using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.IAM.Application.Tenant.Accounts.GetById;

/// <summary>
/// Query retrieving a single <see cref="TenantAccountDto"/> by its unique identifier.
/// </summary>
/// <param name="AccountId">The unique identifier of the Tenant account to look up.</param>
public sealed record GetTenantAccountByIdQuery(Guid AccountId) : IQuery<TenantAccountDto>;
