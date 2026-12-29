using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.IAM.Domain.Tenant.Delegations;
using Cohesio.IAM.Domain.Tenant.Memberships;

namespace Cohesio.IAM.Application.Tenant.Abstractions;

public interface ITenantAuthorizationDelegationRepository
{
    Task<TenantAuthorizationDelegation?> GetByIdAsync(
        TenantAuthorizationDelegationId id,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TenantAuthorizationDelegation>> GetByDelegateMembershipIdAsync(
        TenantMembershipId delegateMembershipId,
        CancellationToken cancellationToken = default);
    Task AddAsync(TenantAuthorizationDelegation delegation, CancellationToken cancellationToken = default);
}
