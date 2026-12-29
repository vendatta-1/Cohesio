using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.IAM.Application.Tenant.Abstractions;
using Cohesio.IAM.Domain.Tenant.Memberships;
using Cohesio.IAM.Domain.Tenant.RoleAssignments;
using Microsoft.EntityFrameworkCore;

namespace Cohesio.IAM.Infrastructure.Tenant.Persistence.Repositories;

internal sealed class TenantRoleAssignmentRepository(TenantIamDbContext dbContext) : ITenantRoleAssignmentRepository
{
    public Task<TenantRoleAssignment?> GetByIdAsync(
        TenantRoleAssignmentId id,
        CancellationToken cancellationToken = default) =>
        dbContext.RoleAssignments.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);

    public async Task<IReadOnlyList<TenantRoleAssignment>> GetByMembershipIdAsync(
        TenantMembershipId membershipId,
        CancellationToken cancellationToken = default) =>
        await dbContext.RoleAssignments
            .Where(x => x.MembershipId == membershipId)
            .ToListAsync(cancellationToken);

    public async Task AddAsync(TenantRoleAssignment assignment, CancellationToken cancellationToken = default) =>
        await dbContext.RoleAssignments.AddAsync(assignment, cancellationToken);
}
