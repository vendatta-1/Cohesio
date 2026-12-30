using System;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.Billing.Domain;
using Cohesio.Billing.Infrastructure.Persistence;
using Cohesio.BuildingBlocks.Application.Abstractions.Modules;
using Microsoft.EntityFrameworkCore;

namespace Cohesio.Billing.Infrastructure.Services;

/// <summary>Evaluates commercial plan limits for Tenancy against active Tenant subscriptions.</summary>
public sealed class TenantEntitlementChecker(BillingDbContext dbContext) : ITenantEntitlementChecker
{
    public async Task<bool> CanCreateAcademyAsync(Guid tenantId, int currentAcademyCount, CancellationToken cancellationToken = default)
    {
        var version = await GetActivePlanVersionAsync(tenantId, cancellationToken);
        return version is null || currentAcademyCount < version.MaxAcademies;
    }

    public async Task<bool> CanCreateBranchAsync(Guid tenantId, int currentBranchCount, CancellationToken cancellationToken = default)
    {
        var version = await GetActivePlanVersionAsync(tenantId, cancellationToken);
        return version is null || currentBranchCount < version.MaxBranchesPerAcademy;
    }

    public async Task<bool> CanCreateUserAsync(Guid tenantId, int currentUserCount, CancellationToken cancellationToken = default)
    {
        var version = await GetActivePlanVersionAsync(tenantId, cancellationToken);
        return version is null || currentUserCount < version.MaxUsers;
    }

    private async Task<PlanVersion?> GetActivePlanVersionAsync(Guid tenantId, CancellationToken ct)
    {
        var sub = await dbContext.Subscriptions.AsNoTracking()
            .FirstOrDefaultAsync(s => s.TenantId == tenantId && (s.Status == SubscriptionStatus.Active || s.Status == SubscriptionStatus.Trialing), ct);

        return sub is null ? null : await dbContext.PlanVersions.AsNoTracking().FirstOrDefaultAsync(v => v.Id == sub.CurrentPlanVersionId, ct);
    }
}
