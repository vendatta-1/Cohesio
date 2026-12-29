using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.IAM.Domain.Platform.Operators;

namespace Cohesio.IAM.Application.Platform.Abstractions;

public interface IPlatformOperatorRepository
{
    Task<PlatformOperator?> GetByIdAsync(PlatformOperatorId id, CancellationToken cancellationToken = default);
    Task<PlatformOperator?> GetByIdentityUserIdAsync(PlatformIdentityUserId identityUserId, CancellationToken cancellationToken = default);
    Task<bool> ExistsByIdentityUserIdAsync(PlatformIdentityUserId identityUserId, CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<PlatformOperator> Items, int TotalCount)> ListAsync(
        int pageNumber,
        int pageSize,
        PlatformOperatorStatus? status = null,
        CancellationToken cancellationToken = default);
    Task AddAsync(PlatformOperator platformOperator, CancellationToken cancellationToken = default);
}
