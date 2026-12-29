using System.Threading;
using System.Threading.Tasks;
using Cohesio.IAM.Domain.Academy.Accounts;
using Cohesio.IAM.Domain.Academy.Memberships;

namespace Cohesio.IAM.Application.Academy.Abstractions;

/// <summary>Repository contract for <see cref="AcademyMembership"/> aggregates inside the current Academy database.</summary>
public interface IAcademyMembershipRepository
{
    Task<AcademyMembership?> GetByIdAsync(AcademyMembershipId id, CancellationToken cancellationToken = default);
    Task<AcademyMembership?> GetByAccountIdAsync(AcademyAccountId accountId, CancellationToken cancellationToken = default);
    Task AddAsync(AcademyMembership membership, CancellationToken cancellationToken = default);
}
