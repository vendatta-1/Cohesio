using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.IAM.Domain.Platform.Operators;
using Cohesio.IAM.Domain.Platform.RoleAssignments;

namespace Cohesio.IAM.Application.Platform.Abstractions;

public interface IPlatformRoleAssignmentRepository
{
    Task<PlatformRoleAssignment?> GetByIdAsync(PlatformRoleAssignmentId id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PlatformRoleAssignment>> GetByOperatorIdAsync(
        PlatformOperatorId operatorId,
        CancellationToken cancellationToken = default);
    Task AddAsync(PlatformRoleAssignment assignment, CancellationToken cancellationToken = default);
}
