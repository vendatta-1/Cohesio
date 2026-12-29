using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.IAM.Application.Platform.Abstractions;
using Cohesio.IAM.Domain.Platform.Delegations;
using Cohesio.IAM.Domain.Platform.Operators;
using Microsoft.EntityFrameworkCore;

namespace Cohesio.IAM.Infrastructure.Platform.Persistence.Repositories;

internal sealed class PlatformAuthorizationDelegationRepository(PlatformIamDbContext dbContext)
    : IPlatformAuthorizationDelegationRepository
{
    public Task<PlatformAuthorizationDelegation?> GetByIdAsync(
        PlatformAuthorizationDelegationId id,
        CancellationToken cancellationToken = default) =>
        dbContext.Delegations.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);

    public async Task<IReadOnlyList<PlatformAuthorizationDelegation>> GetByDelegateOperatorIdAsync(
        PlatformOperatorId delegateOperatorId,
        CancellationToken cancellationToken = default) =>
        await dbContext.Delegations
            .Where(x => x.DelegateOperatorId == delegateOperatorId)
            .ToListAsync(cancellationToken);

    public async Task AddAsync(PlatformAuthorizationDelegation delegation, CancellationToken cancellationToken = default) =>
        await dbContext.Delegations.AddAsync(delegation, cancellationToken);
}
