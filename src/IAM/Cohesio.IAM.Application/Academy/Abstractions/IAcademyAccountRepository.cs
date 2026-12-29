using System;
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
    Task AddAsync(AcademyAccount account, CancellationToken cancellationToken = default);
}
