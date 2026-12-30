using System;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.IAM.Application.Academy.Abstractions;

namespace Cohesio.Offerings.Application.Tests;

/// <summary>Stub branch validator approving a configured branch pair for Offerings Application tests.</summary>
public sealed class StubAcademyBranchValidator(Guid validAcademyId, Guid validBranchId) : IAcademyBranchValidator
{
    public Task<bool> BranchBelongsToAcademyAsync(Guid academyId, Guid branchId, CancellationToken cancellationToken = default) =>
        Task.FromResult(academyId == validAcademyId && branchId == validBranchId);
}
