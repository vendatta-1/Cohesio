using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.IAM.Domain.Academy.Permissions;

namespace Cohesio.IAM.Application.Academy.Abstractions;

/// <summary>Repository contract for registered <see cref="AcademyPermission"/> definitions.</summary>
public interface IAcademyPermissionRepository
{
    Task<AcademyPermission?> GetByIdAsync(AcademyPermissionId id, CancellationToken cancellationToken = default);
    Task<AcademyPermission?> GetByCodeAsync(AcademyPermissionCode code, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AcademyPermission>> ListAllAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<AcademyPermission>>([]);
    Task AddAsync(AcademyPermission permission, CancellationToken cancellationToken = default);
}
