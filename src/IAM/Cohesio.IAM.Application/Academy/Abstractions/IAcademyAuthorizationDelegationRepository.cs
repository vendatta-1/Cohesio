using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.IAM.Domain.Academy.Delegations;
using Cohesio.IAM.Domain.Academy.Memberships;

namespace Cohesio.IAM.Application.Academy.Abstractions;

/// <summary>Repository contract for <see cref="AcademyAuthorizationDelegation"/> aggregates.</summary>
public interface IAcademyAuthorizationDelegationRepository
{
    Task<AcademyAuthorizationDelegation?> GetByIdAsync(
        AcademyAuthorizationDelegationId id,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AcademyAuthorizationDelegation>> GetByDelegateMembershipIdAsync(
        AcademyMembershipId delegateMembershipId,
        CancellationToken cancellationToken = default);
    Task AddAsync(AcademyAuthorizationDelegation delegation, CancellationToken cancellationToken = default);
}
