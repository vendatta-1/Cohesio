using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.IAM.Application.Platform.Abstractions;
using Cohesio.IAM.Domain.Platform.Operators;
using Cohesio.IAM.Domain.Platform.RoleAssignments;
using Microsoft.EntityFrameworkCore;

namespace Cohesio.IAM.Infrastructure.Platform.Persistence.Repositories;

internal sealed class PlatformRoleAssignmentRepository(PlatformIamDbContext dbContext) : IPlatformRoleAssignmentRepository
{
    public Task<PlatformRoleAssignment?> GetByIdAsync(
        PlatformRoleAssignmentId id,
        CancellationToken cancellationToken = default) =>
        dbContext.RoleAssignments.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);

    public async Task<IReadOnlyList<PlatformRoleAssignment>> GetByOperatorIdAsync(
        PlatformOperatorId operatorId,
        CancellationToken cancellationToken = default) =>
        await dbContext.RoleAssignments
            .Where(x => x.OperatorId == operatorId)
            .ToListAsync(cancellationToken);

    public async Task AddAsync(PlatformRoleAssignment assignment, CancellationToken cancellationToken = default) =>
        await dbContext.RoleAssignments.AddAsync(assignment, cancellationToken);
}
