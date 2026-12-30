using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.IAM.Application.Platform.Abstractions;
using Cohesio.IAM.Domain.Platform.Permissions;
using Microsoft.EntityFrameworkCore;

namespace Cohesio.IAM.Infrastructure.Platform.Persistence.Repositories;

internal sealed class PlatformPermissionRepository(PlatformIamDbContext dbContext) : IPlatformPermissionRepository
{
    public Task<PlatformPermission?> GetByIdAsync(PlatformPermissionId id, CancellationToken cancellationToken = default) =>
        dbContext.Permissions.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);

    public Task<PlatformPermission?> GetByCodeAsync(PlatformPermissionCode code, CancellationToken cancellationToken = default) =>
        dbContext.Permissions.SingleOrDefaultAsync(x => x.Code == code, cancellationToken);

    public async Task<IReadOnlyList<PlatformPermission>> GetByIdsAsync(
        IReadOnlyCollection<PlatformPermissionId> ids,
        CancellationToken cancellationToken = default)
    {
        if (ids.Count == 0)
            return [];

        return await dbContext.Permissions
            .Where(x => ids.Contains(x.Id))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<PlatformPermission>> ListAllAsync(CancellationToken cancellationToken = default) =>
        await dbContext.Permissions.AsNoTracking().OrderBy(x => x.Resource).ThenBy(x => x.Name).ToListAsync(cancellationToken);

    public async Task AddAsync(PlatformPermission permission, CancellationToken cancellationToken = default) =>
        await dbContext.Permissions.AddAsync(permission, cancellationToken);
}
