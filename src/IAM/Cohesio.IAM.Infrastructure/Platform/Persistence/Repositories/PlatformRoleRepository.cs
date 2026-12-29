using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.IAM.Application.Platform.Abstractions;
using Cohesio.IAM.Domain.Platform.Roles;
using Microsoft.EntityFrameworkCore;

namespace Cohesio.IAM.Infrastructure.Platform.Persistence.Repositories;

internal sealed class PlatformRoleRepository(PlatformIamDbContext dbContext) : IPlatformRoleRepository
{
    public Task<PlatformRole?> GetByIdAsync(PlatformRoleId id, CancellationToken cancellationToken = default) =>
        dbContext.Roles
            .Include(x => x.Permissions)
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);

    public Task<PlatformRole?> GetByCodeAsync(PlatformRoleCode code, CancellationToken cancellationToken = default) =>
        dbContext.Roles
            .Include(x => x.Permissions)
            .SingleOrDefaultAsync(x => x.Code == code, cancellationToken);

    public Task<bool> ExistsByCodeAsync(PlatformRoleCode code, CancellationToken cancellationToken = default) =>
        dbContext.Roles.AnyAsync(x => x.Code == code, cancellationToken);

    public async Task<IReadOnlyList<PlatformRole>> GetByIdsAsync(
        IReadOnlyCollection<PlatformRoleId> ids,
        CancellationToken cancellationToken = default)
    {
        if (ids.Count == 0)
            return [];

        return await dbContext.Roles
            .Include(x => x.Permissions)
            .Where(x => ids.Contains(x.Id))
            .ToListAsync(cancellationToken);
    }

    public async Task<(IReadOnlyList<PlatformRole> Items, int TotalCount)> ListAsync(
        int pageNumber,
        int pageSize,
        PlatformRoleStatus? status = null,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Roles.AsNoTracking().Include(x => x.Permissions).AsQueryable();
        if (status.HasValue)
            query = query.Where(x => x.Status == status.Value);

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderBy(x => x.Code)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task AddAsync(PlatformRole role, CancellationToken cancellationToken = default) =>
        await dbContext.Roles.AddAsync(role, cancellationToken);
}
