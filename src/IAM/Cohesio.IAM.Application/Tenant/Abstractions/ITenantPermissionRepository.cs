using System.Threading;
using System.Threading.Tasks;
using Cohesio.IAM.Domain.Tenant.Permissions;

namespace Cohesio.IAM.Application.Tenant.Abstractions;

public interface ITenantPermissionRepository
{
    Task<TenantPermission?> GetByIdAsync(TenantPermissionId id, CancellationToken cancellationToken = default);
    Task<TenantPermission?> GetByCodeAsync(TenantPermissionCode code, CancellationToken cancellationToken = default);
    Task AddAsync(TenantPermission permission, CancellationToken cancellationToken = default);
}
