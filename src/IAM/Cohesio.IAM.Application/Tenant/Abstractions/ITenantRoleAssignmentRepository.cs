using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.IAM.Domain.Tenant.Memberships;
using Cohesio.IAM.Domain.Tenant.RoleAssignments;

namespace Cohesio.IAM.Application.Tenant.Abstractions;

public interface ITenantRoleAssignmentRepository
{
    Task<TenantRoleAssignment?> GetByIdAsync(TenantRoleAssignmentId id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TenantRoleAssignment>> GetByMembershipIdAsync(
        TenantMembershipId membershipId,
        CancellationToken cancellationToken = default);
    Task AddAsync(TenantRoleAssignment assignment, CancellationToken cancellationToken = default);
}
