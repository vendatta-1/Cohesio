using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.Billing.Application.Subscriptions;

/// <summary>Query retrieving live resource consumption and remaining quota seats for the active Tenant.</summary>
public sealed record GetTenantBillingUsageQuery : IQuery<TenantBillingUsageDto>;
