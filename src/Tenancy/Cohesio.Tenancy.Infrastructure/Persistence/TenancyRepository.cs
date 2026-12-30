using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.Tenancy.Application.Abstractions;
using Cohesio.Tenancy.Domain;
using Microsoft.EntityFrameworkCore;

namespace Cohesio.Tenancy.Infrastructure.Persistence;

/// <summary>EF Core implementation of <see cref="ITenancyRepository"/>.</summary>
public sealed class TenancyRepository(TenancyDbContext db) : ITenancyRepository
{
    public Task<bool> TenantNameExistsAsync(string normalizedName, CancellationToken ct = default) =>
        db.Tenants.AnyAsync(t => t.NormalizedName == normalizedName, ct);

    public Task<Tenant?> GetTenantByIdAsync(Guid tenantId, CancellationToken ct = default) =>
        db.Tenants.FirstOrDefaultAsync(t => t.Id == tenantId, ct);

    public async Task<IReadOnlyList<Tenant>> ListTenantsAsync(CancellationToken ct = default) =>
        await db.Tenants.AsNoTracking().OrderBy(t => t.Name).ToListAsync(ct);

    public Task AddTenantAsync(Tenant tenant, CancellationToken ct = default)
    {
        db.Tenants.Add(tenant);
        return Task.CompletedTask;
    }

    public Task<Academy?> GetAcademyByIdAsync(Guid academyId, CancellationToken ct = default) =>
        db.Academies.FirstOrDefaultAsync(a => a.Id == academyId, ct);

    public async Task<IReadOnlyList<Academy>> ListAcademiesAsync(Guid? tenantId, CancellationToken ct = default)
    {
        var query = db.Academies.AsNoTracking();
        if (tenantId.HasValue)
            query = query.Where(a => a.TenantId == tenantId.Value);
        return await query.OrderBy(a => a.Name).ToListAsync(ct);
    }

    public Task<int> CountNonArchivedAcademiesAsync(Guid tenantId, CancellationToken ct = default) =>
        db.Academies.CountAsync(a => a.TenantId == tenantId && a.Status != AcademyStatus.Archived, ct);

    public Task AddAcademyAsync(Academy academy, CancellationToken ct = default)
    {
        db.Academies.Add(academy);
        return Task.CompletedTask;
    }

    public Task AddDatabaseRegistrationAsync(AcademyDatabaseRegistration registration, CancellationToken ct = default)
    {
        db.DatabaseRegistrations.Add(registration);
        return Task.CompletedTask;
    }

    public async Task<IReadOnlyList<Branch>> ListBranchesAsync(Guid academyId, CancellationToken ct = default) =>
        await db.Branches.AsNoTracking().Where(b => b.AcademyId == academyId).OrderBy(b => b.Name).ToListAsync(ct);

    public Task<int> CountNonArchivedBranchesAsync(Guid academyId, CancellationToken ct = default) =>
        db.Branches.CountAsync(b => b.AcademyId == academyId && b.Status != BranchStatus.Archived, ct);

    public Task AddBranchAsync(Branch branch, CancellationToken ct = default)
    {
        db.Branches.Add(branch);
        return Task.CompletedTask;
    }

    public Task<bool> HostnameExistsAsync(string normalizedHostname, CancellationToken ct = default) =>
        db.AcademyDomains.AnyAsync(d => d.NormalizedHostname == normalizedHostname, ct);

    public Task<AcademyDomain?> GetVerifiedDomainByHostnameAsync(string normalizedHostname, CancellationToken ct = default) =>
        db.AcademyDomains.AsNoTracking()
            .FirstOrDefaultAsync(d => d.NormalizedHostname == normalizedHostname && d.VerificationStatus == DomainVerificationStatus.Verified, ct);

    public async Task<IReadOnlyList<AcademyDomain>> GetPrimaryDomainsAsync(Guid academyId, CancellationToken ct = default) =>
        await db.AcademyDomains.Where(d => d.AcademyId == academyId && d.IsPrimary).ToListAsync(ct);

    public Task AddDomainAsync(AcademyDomain domain, CancellationToken ct = default)
    {
        db.AcademyDomains.Add(domain);
        return Task.CompletedTask;
    }
}
