using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Modules;
using Cohesio.IAM.Domain.Academy.Accounts;
using Cohesio.IAM.Domain.Tenant.Memberships;
using Cohesio.IAM.Infrastructure.Academy.Persistence;
using Cohesio.IAM.Infrastructure.Tenant.Persistence;
using Cohesio.Tenancy.Domain;
using Cohesio.Tenancy.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Cohesio.Api.Providers;

/// <summary>
/// Composition-root implementation of <see cref="ITenantUsageProvider"/> that aggregates live resource usage
/// (Academies, Branches per Academy, Tenant IAM memberships, and Academy IAM accounts) for Billing quota displays.
/// </summary>
public sealed class TenantUsageProvider(
    TenancyDbContext tenancyDb,
    TenantIamDbContext tenantIamDb,
    AcademyIamDbContext academyIamDb) : ITenantUsageProvider
{
    /// <inheritdoc />
    public async Task<TenantResourceUsage> GetUsageAsync(Guid tenantId, CancellationToken cancellationToken = default)
    {
        var academyIds = await tenancyDb.Academies
            .AsNoTracking()
            .Where(a => a.TenantId == tenantId && a.Status != AcademyStatus.Archived)
            .Select(a => a.Id)
            .ToListAsync(cancellationToken);

        var branchCounts = academyIds.Count == 0
            ? new Dictionary<Guid, int>()
            : await tenancyDb.Branches
                .AsNoTracking()
                .Where(b => academyIds.Contains(b.AcademyId) && b.Status != BranchStatus.Archived)
                .GroupBy(b => b.AcademyId)
                .Select(g => new { AcademyId = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.AcademyId, x => x.Count, cancellationToken);

        var totalBranches = branchCounts.Values.Sum();

        var tenantAccountsCount = await tenantIamDb.Memberships
            .AsNoTracking()
            .CountAsync(m => m.TenantId == tenantId && m.Status != TenantMembershipStatus.Revoked, cancellationToken);

        var academyAccountsCount = academyIds.Count == 0
            ? 0
            : await academyIamDb.Accounts
                .AsNoTracking()
                .CountAsync(a => academyIds.Contains(a.AcademyId) && a.Status != AcademyAccountStatus.Deactivated, cancellationToken);

        return new TenantResourceUsage(
            academyIds.Count,
            totalBranches,
            branchCounts,
            tenantAccountsCount,
            academyAccountsCount);
    }
}
