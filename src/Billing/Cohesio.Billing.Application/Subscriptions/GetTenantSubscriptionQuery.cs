using Cohesio.BuildingBlocks.Application.Messaging;

namespace Cohesio.Billing.Application.Subscriptions;

/// <summary>Query returning the active Tenant's current subscription and entitlements.</summary>
public sealed record GetTenantSubscriptionQuery : IQuery<TenantSubscriptionDto>;
