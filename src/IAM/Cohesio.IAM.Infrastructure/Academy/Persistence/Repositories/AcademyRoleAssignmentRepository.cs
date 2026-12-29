using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.IAM.Application.Academy.Abstractions;
using Cohesio.IAM.Domain.Academy.Memberships;
using Cohesio.IAM.Domain.Academy.RoleAssignments;
using Microsoft.EntityFrameworkCore;

namespace Cohesio.IAM.Infrastructure.Academy.Persistence.Repositories;

/// <summary>EF Core repository implementation for scoped <see cref="AcademyRoleAssignment"/> aggregates.</summary>
internal sealed class AcademyRoleAssignmentRepository(AcademyIamDbContext dbContext) : IAcademyRoleAssignmentRepository
{
    public Task<AcademyRoleAssignment?> GetByIdAsync(
        AcademyRoleAssignmentId id,
        CancellationToken cancellationToken = default) =>
        dbContext.RoleAssignments.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);

    public async Task<IReadOnlyList<AcademyRoleAssignment>> GetByMembershipIdAsync(
        AcademyMembershipId membershipId,
        CancellationToken cancellationToken = default) =>
        await dbContext.RoleAssignments
            .Where(x => x.MembershipId == membershipId)
            .ToListAsync(cancellationToken);

    public async Task AddAsync(AcademyRoleAssignment assignment, CancellationToken cancellationToken = default) =>
        await dbContext.RoleAssignments.AddAsync(assignment, cancellationToken);
}
