using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.IAM.Application.Academy.Abstractions;
using Cohesio.IAM.Domain.Academy.Roles;
using Microsoft.EntityFrameworkCore;

namespace Cohesio.IAM.Infrastructure.Academy.Persistence.Repositories;

/// <summary>EF Core repository implementation for Academy-local <see cref="AcademyRole"/> aggregates.</summary>
internal sealed class AcademyRoleRepository(AcademyIamDbContext dbContext) : IAcademyRoleRepository
{
    public Task<AcademyRole?> GetByIdAsync(AcademyRoleId id, CancellationToken cancellationToken = default) =>
        dbContext.Roles
            .Include(x => x.Permissions)
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);

    public Task<bool> ExistsByCodeAsync(AcademyRoleCode code, CancellationToken cancellationToken = default) =>
        dbContext.Roles.AnyAsync(x => x.Code == code, cancellationToken);

    public async Task<IReadOnlyList<AcademyRole>> GetByIdsAsync(
        IReadOnlyCollection<AcademyRoleId> ids,
        CancellationToken cancellationToken = default)
    {
        if (ids.Count == 0)
            return [];

        return await dbContext.Roles
            .Include(x => x.Permissions)
            .Where(x => ids.Contains(x.Id))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<AcademyRole>> ListByAcademyAsync(Guid academyId, CancellationToken cancellationToken = default) =>
        await dbContext.Roles
            .AsNoTracking()
            .Include(x => x.Permissions)
            .Where(x => x.AcademyId == academyId)
            .OrderBy(x => x.Name)
            .ToListAsync(cancellationToken);

    public async Task AddAsync(AcademyRole role, CancellationToken cancellationToken = default) =>
        await dbContext.Roles.AddAsync(role, cancellationToken);
}
