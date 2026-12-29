using System;
using System.Threading;
using System.Threading.Tasks;

namespace Cohesio.IAM.Application.Academy.Abstractions;

/// <summary>
/// Contract used by Academy IAM to verify Branch ownership against the Tenancy module without
/// directly accessing Tenancy tables or persistence contexts (ADR-0022 §4.2).
/// </summary>
public interface IAcademyBranchValidator
{
    /// <summary>
    /// Verifies that <paramref name="branchId"/> exists and belongs to <paramref name="academyId"/>.
    /// </summary>
    /// <param name="academyId">The trusted owning Academy identifier.</param>
    /// <param name="branchId">The requested Branch identifier to validate.</param>
    /// <param name="cancellationToken">A cancellation token for the asynchronous check.</param>
    /// <returns><see langword="true"/> when the branch belongs to the academy; otherwise <see langword="false"/>.</returns>
    Task<bool> BranchBelongsToAcademyAsync(Guid academyId, Guid branchId, CancellationToken cancellationToken = default);
}
