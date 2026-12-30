using System;
using System.Threading;
using System.Threading.Tasks;

namespace Cohesio.BuildingBlocks.Application.Abstractions.Modules;

/// <summary>
/// Cross-module port allowing Subscription &amp; Billing to read live resource counts
/// (Academies, Branches, and IAM accounts) without coupling directly to Tenancy or IAM DbContexts.
/// </summary>
public interface ITenantUsageProvider
{
    /// <summary>Returns live resource consumption metrics for <paramref name="tenantId"/>.</summary>
    Task<TenantResourceUsage> GetUsageAsync(Guid tenantId, CancellationToken cancellationToken = default);
}
