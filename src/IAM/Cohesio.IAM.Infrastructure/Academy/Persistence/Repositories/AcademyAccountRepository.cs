using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.IAM.Application.Academy.Abstractions;
using Cohesio.IAM.Domain.Academy.Accounts;
using Microsoft.EntityFrameworkCore;

namespace Cohesio.IAM.Infrastructure.Academy.Persistence.Repositories;

/// <summary>EF Core repository implementation for <see cref="AcademyAccount"/> inside the resolved Academy database.</summary>
internal sealed class AcademyAccountRepository(AcademyIamDbContext dbContext) : IAcademyAccountRepository
{
    public Task<AcademyAccount?> GetByIdAsync(AcademyAccountId id, CancellationToken cancellationToken = default) =>
        dbContext.Accounts.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);

    public Task<AcademyAccount?> GetByIdentityUserIdAsync(
        AcademyIdentityUserId identityUserId,
        CancellationToken cancellationToken = default) =>
        dbContext.Accounts.SingleOrDefaultAsync(x => x.IdentityUserId == identityUserId, cancellationToken);

    public Task<bool> ExistsByIdentityUserIdAsync(
        AcademyIdentityUserId identityUserId,
        CancellationToken cancellationToken = default) =>
        dbContext.Accounts.AnyAsync(x => x.IdentityUserId == identityUserId, cancellationToken);

    public async Task<IReadOnlyList<AcademyAccount>> ListByAcademyAsync(Guid academyId, CancellationToken cancellationToken = default) =>
        await dbContext.Accounts.AsNoTracking().Where(x => x.AcademyId == academyId).OrderByDescending(x => x.CreatedAtUtc).ToListAsync(cancellationToken);

    public async Task AddAsync(AcademyAccount account, CancellationToken cancellationToken = default) =>
        await dbContext.Accounts.AddAsync(account, cancellationToken);
}
