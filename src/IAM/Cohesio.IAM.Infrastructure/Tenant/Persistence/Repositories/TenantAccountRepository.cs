using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.IAM.Application.Tenant.Abstractions;
using Cohesio.IAM.Domain.Tenant.Accounts;
using Microsoft.EntityFrameworkCore;

namespace Cohesio.IAM.Infrastructure.Tenant.Persistence.Repositories;

internal sealed class TenantAccountRepository(TenantIamDbContext dbContext) : ITenantAccountRepository
{
    public Task<TenantAccount?> GetByIdAsync(TenantAccountId id, CancellationToken cancellationToken = default) =>
        dbContext.Accounts.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);

    public Task<TenantAccount?> GetByIdentityUserIdAsync(
        TenantIdentityUserId identityUserId,
        CancellationToken cancellationToken = default) =>
        dbContext.Accounts.SingleOrDefaultAsync(x => x.IdentityUserId == identityUserId, cancellationToken);

    public Task<bool> ExistsByIdentityUserIdAsync(
        TenantIdentityUserId identityUserId,
        CancellationToken cancellationToken = default) =>
        dbContext.Accounts.AnyAsync(x => x.IdentityUserId == identityUserId, cancellationToken);

    public async Task<IReadOnlyList<TenantAccount>> ListAllAsync(CancellationToken cancellationToken = default) =>
        await dbContext.Accounts.AsNoTracking().OrderByDescending(x => x.CreatedAtUtc).ToListAsync(cancellationToken);

    public async Task AddAsync(TenantAccount account, CancellationToken cancellationToken = default) =>
        await dbContext.Accounts.AddAsync(account, cancellationToken);
}
