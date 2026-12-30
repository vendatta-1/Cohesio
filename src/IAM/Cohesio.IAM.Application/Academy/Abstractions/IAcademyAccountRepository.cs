using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.IAM.Domain.Academy.Accounts;

namespace Cohesio.IAM.Application.Academy.Abstractions;

/// <summary>Repository contract for <see cref="AcademyAccount"/> aggregates inside the current Academy database.</summary>
public interface IAcademyAccountRepository
{
    Task<AcademyAccount?> GetByIdAsync(AcademyAccountId id, CancellationToken cancellationToken = default);
    Task<AcademyAccount?> GetByIdentityUserIdAsync(AcademyIdentityUserId identityUserId, CancellationToken cancellationToken = default);
    Task<bool> ExistsByIdentityUserIdAsync(AcademyIdentityUserId identityUserId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AcademyAccount>> ListByAcademyAsync(Guid academyId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<AcademyAccount>>([]);
    Task AddAsync(AcademyAccount account, CancellationToken cancellationToken = default);
}
