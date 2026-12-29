using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.IAM.Domain.Academy.Memberships;
using Cohesio.IAM.Domain.Academy.RoleAssignments;

namespace Cohesio.IAM.Application.Academy.Abstractions;

/// <summary>Repository contract for scoped <see cref="AcademyRoleAssignment"/> aggregates.</summary>
public interface IAcademyRoleAssignmentRepository
{
    Task<AcademyRoleAssignment?> GetByIdAsync(AcademyRoleAssignmentId id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AcademyRoleAssignment>> GetByMembershipIdAsync(
        AcademyMembershipId membershipId,
        CancellationToken cancellationToken = default);
    Task AddAsync(AcademyRoleAssignment assignment, CancellationToken cancellationToken = default);
}
