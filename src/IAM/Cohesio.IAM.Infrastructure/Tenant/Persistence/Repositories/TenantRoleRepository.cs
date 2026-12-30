using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.IAM.Application.Tenant.Abstractions;
using Cohesio.IAM.Domain.Tenant.Roles;
using Microsoft.EntityFrameworkCore;

namespace Cohesio.IAM.Infrastructure.Tenant.Persistence.Repositories;

internal sealed class TenantRoleRepository(TenantIamDbContext dbContext) : ITenantRoleRepository
{
    public Task<TenantRole?> GetByIdAsync(TenantRoleId id, CancellationToken cancellationToken = default) =>
        dbContext.Roles
            .Include(x => x.Permissions)
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);

    public Task<bool> ExistsByCodeAsync(
        TenantRoleCode code,
        Guid? tenantId,
        CancellationToken cancellationToken = default) =>
        dbContext.Roles.AnyAsync(x => x.Code == code && x.TenantId == tenantId, cancellationToken);

    public async Task<IReadOnlyList<TenantRole>> GetByIdsAsync(
        IReadOnlyCollection<TenantRoleId> ids,
        CancellationToken cancellationToken = default)
    {
        if (ids.Count == 0)
            return [];

        return await dbContext.Roles
            .Include(x => x.Permissions)
            .Where(x => ids.Contains(x.Id))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<TenantRole>> ListByTenantIdAsync(
        Guid? tenantId,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Roles.AsNoTracking().Include(x => x.Permissions).AsQueryable();
        if (tenantId.HasValue && tenantId.Value != Guid.Empty)
            query = query.Where(x => x.TenantId == null || x.TenantId == tenantId.Value);
        return await query.OrderBy(x => x.Name).ToListAsync(cancellationToken);
    }

    public async Task AddAsync(TenantRole role, CancellationToken cancellationToken = default) =>
        await dbContext.Roles.AddAsync(role, cancellationToken);
}
