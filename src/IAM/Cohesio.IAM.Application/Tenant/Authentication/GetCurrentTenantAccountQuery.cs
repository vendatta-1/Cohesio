using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.IAM.Application.Tenant.Authentication;

/// <summary>
/// Query to retrieve safe profile and membership summary metadata for the currently authenticated Tenant Account.
/// </summary>
public sealed record GetCurrentTenantAccountQuery : IQuery<TenantCurrentAccountDto>;
