using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.IAM.Application.Academy.Abstractions;
using Cohesio.IAM.Domain.Academy.Permissions;
using Microsoft.EntityFrameworkCore;

namespace Cohesio.IAM.Infrastructure.Academy.Persistence.Repositories;

/// <summary>EF Core repository implementation for registered <see cref="AcademyPermission"/> entries.</summary>
internal sealed class AcademyPermissionRepository(AcademyIamDbContext dbContext) : IAcademyPermissionRepository
{
    public Task<AcademyPermission?> GetByIdAsync(AcademyPermissionId id, CancellationToken cancellationToken = default) =>
        dbContext.Permissions.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);

    public Task<AcademyPermission?> GetByCodeAsync(AcademyPermissionCode code, CancellationToken cancellationToken = default) =>
        dbContext.Permissions.SingleOrDefaultAsync(x => x.Code == code, cancellationToken);

    public async Task<IReadOnlyList<AcademyPermission>> ListAllAsync(CancellationToken cancellationToken = default) =>
        await dbContext.Permissions.AsNoTracking().OrderBy(x => x.Module).ThenBy(x => x.Name).ToListAsync(cancellationToken);

    public async Task AddAsync(AcademyPermission permission, CancellationToken cancellationToken = default) =>
        await dbContext.Permissions.AddAsync(permission, cancellationToken);
}
