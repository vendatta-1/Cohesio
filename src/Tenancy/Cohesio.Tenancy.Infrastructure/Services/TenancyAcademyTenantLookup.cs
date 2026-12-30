using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Modules;
using Cohesio.Tenancy.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Cohesio.Tenancy.Infrastructure.Services;

/// <summary>
/// Resolves the owning Tenant ID for an Academy from the Control Plane Tenancy database.
/// </summary>
public sealed class TenancyAcademyTenantLookup(TenancyDbContext dbContext) : IAcademyTenantLookup
{
    /// <inheritdoc />
    public async Task<Guid?> GetTenantIdForAcademyAsync(Guid academyId, CancellationToken cancellationToken = default)
    {
        return await dbContext.Academies
            .AsNoTracking()
            .Where(a => a.Id == academyId)
            .Select(a => (Guid?)a.TenantId)
            .FirstOrDefaultAsync(cancellationToken);
    }
}
