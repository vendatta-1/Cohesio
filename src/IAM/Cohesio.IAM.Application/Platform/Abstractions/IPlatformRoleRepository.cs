using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.IAM.Domain.Platform.Roles;

namespace Cohesio.IAM.Application.Platform.Abstractions;

public interface IPlatformRoleRepository
{
    Task<PlatformRole?> GetByIdAsync(PlatformRoleId id, CancellationToken cancellationToken = default);
    Task<PlatformRole?> GetByCodeAsync(PlatformRoleCode code, CancellationToken cancellationToken = default);
    Task<bool> ExistsByCodeAsync(PlatformRoleCode code, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PlatformRole>> GetByIdsAsync(
        IReadOnlyCollection<PlatformRoleId> ids,
        CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<PlatformRole> Items, int TotalCount)> ListAsync(
        int pageNumber,
        int pageSize,
        PlatformRoleStatus? status = null,
        CancellationToken cancellationToken = default);
    Task AddAsync(PlatformRole role, CancellationToken cancellationToken = default);
}
