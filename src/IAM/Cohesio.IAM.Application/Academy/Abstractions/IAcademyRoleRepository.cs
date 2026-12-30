using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.IAM.Domain.Academy.Roles;

namespace Cohesio.IAM.Application.Academy.Abstractions;

/// <summary>Repository contract for Academy-local <see cref="AcademyRole"/> aggregates.</summary>
public interface IAcademyRoleRepository
{
    Task<AcademyRole?> GetByIdAsync(AcademyRoleId id, CancellationToken cancellationToken = default);
    Task<bool> ExistsByCodeAsync(AcademyRoleCode code, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AcademyRole>> GetByIdsAsync(
        IReadOnlyCollection<AcademyRoleId> ids,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AcademyRole>> ListByAcademyAsync(Guid academyId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<AcademyRole>>([]);
    Task AddAsync(AcademyRole role, CancellationToken cancellationToken = default);
}
