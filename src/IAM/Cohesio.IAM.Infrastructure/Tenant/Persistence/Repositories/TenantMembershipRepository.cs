using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.IAM.Application.Tenant.Abstractions;
using Cohesio.IAM.Domain.Tenant.Accounts;
using Cohesio.IAM.Domain.Tenant.Memberships;
using Microsoft.EntityFrameworkCore;

namespace Cohesio.IAM.Infrastructure.Tenant.Persistence.Repositories;

internal sealed class TenantMembershipRepository(TenantIamDbContext dbContext) : ITenantMembershipRepository
{
    public Task<TenantMembership?> GetByIdAsync(TenantMembershipId id, CancellationToken cancellationToken = default) =>
        dbContext.Memberships.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);

    public Task<TenantMembership?> GetActiveOrPendingAsync(
        TenantAccountId accountId,
        Guid tenantId,
        CancellationToken cancellationToken = default) =>
        dbContext.Memberships.SingleOrDefaultAsync(
            x => x.TenantAccountId == accountId &&
                 x.TenantId == tenantId &&
                 (x.Status == TenantMembershipStatus.Active || x.Status == TenantMembershipStatus.Pending),
            cancellationToken);

    public async Task<IReadOnlyList<TenantMembership>> GetByAccountIdAsync(
        TenantAccountId accountId,
        CancellationToken cancellationToken = default) =>
        await dbContext.Memberships
            .Where(x => x.TenantAccountId == accountId)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<TenantMembership>> ListByTenantIdAsync(
        Guid? tenantId,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Memberships.AsNoTracking();
        if (tenantId.HasValue && tenantId.Value != Guid.Empty)
            query = query.Where(x => x.TenantId == tenantId.Value);
        return await query.OrderByDescending(x => x.CreatedAtUtc).ToListAsync(cancellationToken);
    }

    public async Task AddAsync(TenantMembership membership, CancellationToken cancellationToken = default) =>
        await dbContext.Memberships.AddAsync(membership, cancellationToken);
}
