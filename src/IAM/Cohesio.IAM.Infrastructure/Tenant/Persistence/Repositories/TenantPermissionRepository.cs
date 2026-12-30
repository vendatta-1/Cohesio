using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.IAM.Application.Tenant.Abstractions;
using Cohesio.IAM.Domain.Tenant.Permissions;
using Microsoft.EntityFrameworkCore;

namespace Cohesio.IAM.Infrastructure.Tenant.Persistence.Repositories;

internal sealed class TenantPermissionRepository(TenantIamDbContext dbContext) : ITenantPermissionRepository
{
    public Task<TenantPermission?> GetByIdAsync(TenantPermissionId id, CancellationToken cancellationToken = default) =>
        dbContext.Permissions.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);

    public Task<TenantPermission?> GetByCodeAsync(TenantPermissionCode code, CancellationToken cancellationToken = default) =>
        dbContext.Permissions.SingleOrDefaultAsync(x => x.Code == code, cancellationToken);

    public async Task<IReadOnlyList<TenantPermission>> ListAllAsync(CancellationToken cancellationToken = default) =>
        await dbContext.Permissions.AsNoTracking().OrderBy(x => x.Category).ThenBy(x => x.Name).ToListAsync(cancellationToken);

    public async Task AddAsync(TenantPermission permission, CancellationToken cancellationToken = default) =>
        await dbContext.Permissions.AddAsync(permission, cancellationToken);
}
