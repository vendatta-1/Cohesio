using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.IAM.Application.Academy.Abstractions;
using Cohesio.IAM.Domain.Academy.Delegations;
using Cohesio.IAM.Domain.Academy.Memberships;
using Microsoft.EntityFrameworkCore;

namespace Cohesio.IAM.Infrastructure.Academy.Persistence.Repositories;

/// <summary>EF Core repository implementation for <see cref="AcademyAuthorizationDelegation"/> aggregates.</summary>
internal sealed class AcademyAuthorizationDelegationRepository(AcademyIamDbContext dbContext)
    : IAcademyAuthorizationDelegationRepository
{
    public Task<AcademyAuthorizationDelegation?> GetByIdAsync(
        AcademyAuthorizationDelegationId id,
        CancellationToken cancellationToken = default) =>
        dbContext.Delegations.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);

    public async Task<IReadOnlyList<AcademyAuthorizationDelegation>> GetByDelegateMembershipIdAsync(
        AcademyMembershipId delegateMembershipId,
        CancellationToken cancellationToken = default) =>
        await dbContext.Delegations
            .Where(x => x.DelegateMembershipId == delegateMembershipId)
            .ToListAsync(cancellationToken);

    public async Task AddAsync(AcademyAuthorizationDelegation delegation, CancellationToken cancellationToken = default) =>
        await dbContext.Delegations.AddAsync(delegation, cancellationToken);
}
