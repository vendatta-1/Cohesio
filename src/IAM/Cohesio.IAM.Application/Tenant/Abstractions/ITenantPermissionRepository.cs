using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.IAM.Domain.Tenant.Permissions;

namespace Cohesio.IAM.Application.Tenant.Abstractions;

public interface ITenantPermissionRepository
{
    Task<TenantPermission?> GetByIdAsync(TenantPermissionId id, CancellationToken cancellationToken = default);
    Task<TenantPermission?> GetByCodeAsync(TenantPermissionCode code, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TenantPermission>> ListAllAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<TenantPermission>>([]);
    Task AddAsync(TenantPermission permission, CancellationToken cancellationToken = default);
}
