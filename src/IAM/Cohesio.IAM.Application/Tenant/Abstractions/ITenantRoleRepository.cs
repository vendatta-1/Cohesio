using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.IAM.Domain.Tenant.Roles;

namespace Cohesio.IAM.Application.Tenant.Abstractions;

public interface ITenantRoleRepository
{
    Task<TenantRole?> GetByIdAsync(TenantRoleId id, CancellationToken cancellationToken = default);
    Task<bool> ExistsByCodeAsync(TenantRoleCode code, Guid? tenantId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TenantRole>> GetByIdsAsync(
        IReadOnlyCollection<TenantRoleId> ids,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TenantRole>> ListByTenantIdAsync(Guid? tenantId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<TenantRole>>([]);
    Task AddAsync(TenantRole role, CancellationToken cancellationToken = default);
}
