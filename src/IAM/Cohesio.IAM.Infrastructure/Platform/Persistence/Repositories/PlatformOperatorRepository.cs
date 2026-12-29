using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.IAM.Application.Platform.Abstractions;
using Cohesio.IAM.Domain.Platform.Operators;
using Microsoft.EntityFrameworkCore;

namespace Cohesio.IAM.Infrastructure.Platform.Persistence.Repositories;

internal sealed class PlatformOperatorRepository(PlatformIamDbContext dbContext) : IPlatformOperatorRepository
{
    public Task<PlatformOperator?> GetByIdAsync(PlatformOperatorId id, CancellationToken cancellationToken = default) =>
        dbContext.Operators.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);

    public Task<PlatformOperator?> GetByIdentityUserIdAsync(
        PlatformIdentityUserId identityUserId,
        CancellationToken cancellationToken = default) =>
        dbContext.Operators.SingleOrDefaultAsync(x => x.IdentityUserId == identityUserId, cancellationToken);

    public Task<bool> ExistsByIdentityUserIdAsync(
        PlatformIdentityUserId identityUserId,
        CancellationToken cancellationToken = default) =>
        dbContext.Operators.AnyAsync(x => x.IdentityUserId == identityUserId, cancellationToken);

    public async Task<(IReadOnlyList<PlatformOperator> Items, int TotalCount)> ListAsync(
        int pageNumber,
        int pageSize,
        PlatformOperatorStatus? status = null,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Operators.AsNoTracking();
        if (status.HasValue)
            query = query.Where(x => x.Status == status.Value);

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderBy(x => x.CreatedAtUtc)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task AddAsync(PlatformOperator platformOperator, CancellationToken cancellationToken = default) =>
        await dbContext.Operators.AddAsync(platformOperator, cancellationToken);
}
