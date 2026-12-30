using System;
using Cohesio.Billing.Domain;

namespace Cohesio.Billing.Application.Subscriptions;

/// <summary>Read model summarizing a Tenant's subscription and active plan limits.</summary>
public sealed record TenantSubscriptionDto(
    Guid SubscriptionId,
    Guid TenantId,
    Guid PlanVersionId,
    SubscriptionStatus Status,
    DateTimeOffset CurrentPeriodStartUtc,
    DateTimeOffset CurrentPeriodEndUtc,
    decimal? Price,
    string? Currency,
    int? MaxAcademies,
    int? MaxBranchesPerAcademy,
    int? MaxUsers);
