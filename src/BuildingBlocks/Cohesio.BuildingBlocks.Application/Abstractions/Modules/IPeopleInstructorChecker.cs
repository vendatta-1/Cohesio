using System;
using System.Threading;
using System.Threading.Tasks;

namespace Cohesio.BuildingBlocks.Application.Abstractions.Modules;

/// <summary>
/// Read-only cross-module contract implemented by People so Course Offerings can validate
/// instructor eligibility inside the same Academy without accessing People persistence directly.
/// </summary>
public interface IPeopleInstructorChecker
{
    /// <summary>Returns <c>true</c> when <paramref name="personId"/> exists in <paramref name="academyId"/> and has an active InstructorProfile.</summary>
    Task<bool> HasActiveInstructorProfileAsync(
        Guid academyId,
        Guid personId,
        CancellationToken cancellationToken = default);
}
