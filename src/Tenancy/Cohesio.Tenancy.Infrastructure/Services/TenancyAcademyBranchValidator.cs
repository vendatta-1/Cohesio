using System;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.IAM.Application.Academy.Abstractions;
using Cohesio.Tenancy.Domain;
using Cohesio.Tenancy.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Cohesio.Tenancy.Infrastructure.Services;

/// <summary>Authoritative Tenancy-backed implementation of <see cref="IAcademyBranchValidator"/>.</summary>
public sealed class TenancyAcademyBranchValidator(TenancyDbContext dbContext) : IAcademyBranchValidator
{
    public Task<bool> BranchBelongsToAcademyAsync(Guid academyId, Guid branchId, CancellationToken cancellationToken = default)
    {
        if (academyId == Guid.Empty || branchId == Guid.Empty)
            return Task.FromResult(false);

        return dbContext.Branches.AnyAsync(
            b => b.Id == branchId && b.AcademyId == academyId && b.Status != BranchStatus.Archived,
            cancellationToken);
    }
}
