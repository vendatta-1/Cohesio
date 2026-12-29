using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.IAM.Application.Tenant.Abstractions;
using Cohesio.IAM.Domain.Tenant.Delegations;
using Cohesio.IAM.Domain.Tenant.Memberships;
using Microsoft.EntityFrameworkCore;

namespace Cohesio.IAM.Infrastructure.Tenant.Persistence.Repositories;

internal sealed class TenantAuthorizationDelegationRepository(TenantIamDbContext dbContext)
    : ITenantAuthorizationDelegationRepository
{
    public Task<TenantAuthorizationDelegation?> GetByIdAsync(
        TenantAuthorizationDelegationId id,
        CancellationToken cancellationToken = default) =>
        dbContext.Delegations.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);

    public async Task<IReadOnlyList<TenantAuthorizationDelegation>> GetByDelegateMembershipIdAsync(
        TenantMembershipId delegateMembershipId,
        CancellationToken cancellationToken = default) =>
        await dbContext.Delegations
            .Where(x => x.DelegateMembershipId == delegateMembershipId)
            .ToListAsync(cancellationToken);

    public async Task AddAsync(TenantAuthorizationDelegation delegation, CancellationToken cancellationToken = default) =>
        await dbContext.Delegations.AddAsync(delegation, cancellationToken);
}
