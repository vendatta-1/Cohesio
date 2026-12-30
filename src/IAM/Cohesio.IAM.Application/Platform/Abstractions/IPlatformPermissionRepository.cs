using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.IAM.Domain.Platform.Permissions;

namespace Cohesio.IAM.Application.Platform.Abstractions;

public interface IPlatformPermissionRepository
{
    Task<PlatformPermission?> GetByIdAsync(PlatformPermissionId id, CancellationToken cancellationToken = default);
    Task<PlatformPermission?> GetByCodeAsync(PlatformPermissionCode code, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PlatformPermission>> GetByIdsAsync(
        IReadOnlyCollection<PlatformPermissionId> ids,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PlatformPermission>> ListAllAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<PlatformPermission>>([]);
    Task AddAsync(PlatformPermission permission, CancellationToken cancellationToken = default);
}
