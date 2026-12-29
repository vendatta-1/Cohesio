using System;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.IAM.Application.Academy.Abstractions;

namespace Cohesio.Api.Providers;

/// <summary>
/// Pre-Tenancy host adapter for <see cref="IAcademyBranchValidator"/>.
/// Validates non-empty Academy and Branch identifiers until the Tenancy module is composed into the host.
/// </summary>
public sealed class HostAcademyBranchValidator : IAcademyBranchValidator
{
    /// <inheritdoc />
    public Task<bool> BranchBelongsToAcademyAsync(
        Guid academyId,
        Guid branchId,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(academyId != Guid.Empty && branchId != Guid.Empty);
    }
}
