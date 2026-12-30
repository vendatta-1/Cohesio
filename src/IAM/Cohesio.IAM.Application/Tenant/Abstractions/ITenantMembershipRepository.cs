using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.IAM.Domain.Tenant.Accounts;
using Cohesio.IAM.Domain.Tenant.Memberships;

namespace Cohesio.IAM.Application.Tenant.Abstractions;

public interface ITenantMembershipRepository
{
    Task<TenantMembership?> GetByIdAsync(TenantMembershipId id, CancellationToken cancellationToken = default);
    Task<TenantMembership?> GetActiveOrPendingAsync(
        TenantAccountId accountId,
        Guid tenantId,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TenantMembership>> GetByAccountIdAsync(
        TenantAccountId accountId,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TenantMembership>> ListByTenantIdAsync(Guid? tenantId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<TenantMembership>>([]);
    Task AddAsync(TenantMembership membership, CancellationToken cancellationToken = default);
}
