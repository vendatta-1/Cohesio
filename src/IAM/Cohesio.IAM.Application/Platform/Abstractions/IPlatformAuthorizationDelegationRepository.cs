using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.IAM.Domain.Platform.Delegations;
using Cohesio.IAM.Domain.Platform.Operators;

namespace Cohesio.IAM.Application.Platform.Abstractions;

public interface IPlatformAuthorizationDelegationRepository
{
    Task<PlatformAuthorizationDelegation?> GetByIdAsync(
        PlatformAuthorizationDelegationId id,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PlatformAuthorizationDelegation>> GetByDelegateOperatorIdAsync(
        PlatformOperatorId delegateOperatorId,
        CancellationToken cancellationToken = default);
    Task AddAsync(PlatformAuthorizationDelegation delegation, CancellationToken cancellationToken = default);
}
