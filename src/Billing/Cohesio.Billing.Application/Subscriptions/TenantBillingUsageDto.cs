using System;
using System.Collections.Generic;
using Cohesio.Billing.Domain;

namespace Cohesio.Billing.Application.Subscriptions;

/// <summary>
/// Live commercial quota and seat consumption summary for a Tenant combining active
/// <see cref="PlanVersion"/> limits with actual Tenancy &amp; IAM counts.
/// </summary>
public sealed record TenantBillingUsageDto(
    Guid TenantId,
    Guid? SubscriptionId,
    Guid? PlanVersionId,
    string? PlanCode,
    string? PlanName,
    SubscriptionStatus? SubscriptionStatus,
    decimal? Price,
    string? Currency,
    BillingInterval? BillingInterval,
    DateTimeOffset? CurrentPeriodEndUtc,
    int UsedAcademies,
    int? MaxAcademies,
    int? RemainingAcademies,
    int TotalBranches,
    int? MaxBranchesPerAcademy,
    IReadOnlyDictionary<Guid, int> BranchesPerAcademy,
    int TenantAccountsCount,
    int AcademyAccountsCount,
    int UsedAccounts,
    int? MaxUsers,
    int? RemainingAccounts);
