using System;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Application.Abstractions.Modules;
using Cohesio.People.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Cohesio.People.Infrastructure.Services;

/// <summary>Cross-module implementation of <see cref="IPeopleInstructorChecker"/> backed by <see cref="PeopleDbContext"/>.</summary>
public sealed class PeopleInstructorChecker(PeopleDbContext db) : IPeopleInstructorChecker
{
    /// <inheritdoc />
    public Task<bool> HasActiveInstructorProfileAsync(Guid academyId, Guid personId, CancellationToken cancellationToken = default) =>
        db.InstructorProfiles.AsNoTracking().AnyAsync(x => x.AcademyId == academyId && x.PersonId == personId && x.IsActive, cancellationToken);
}
