using System.Threading;
using System.Threading.Tasks;
using Cohesio.IAM.Application.Academy.Abstractions;
using Cohesio.IAM.Domain.Academy.Accounts;
using Cohesio.IAM.Domain.Academy.Memberships;
using Microsoft.EntityFrameworkCore;

namespace Cohesio.IAM.Infrastructure.Academy.Persistence.Repositories;

/// <summary>EF Core repository implementation for <see cref="AcademyMembership"/> aggregates.</summary>
internal sealed class AcademyMembershipRepository(AcademyIamDbContext dbContext) : IAcademyMembershipRepository
{
    public Task<AcademyMembership?> GetByIdAsync(AcademyMembershipId id, CancellationToken cancellationToken = default) =>
        dbContext.Memberships.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);

    public Task<AcademyMembership?> GetByAccountIdAsync(
        AcademyAccountId accountId,
        CancellationToken cancellationToken = default) =>
        dbContext.Memberships.SingleOrDefaultAsync(x => x.AcademyAccountId == accountId, cancellationToken);

    public async Task AddAsync(AcademyMembership membership, CancellationToken cancellationToken = default) =>
        await dbContext.Memberships.AddAsync(membership, cancellationToken);
}
