using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.People.Application.Abstractions;
using Cohesio.People.Domain;
using Microsoft.EntityFrameworkCore;

namespace Cohesio.People.Infrastructure.Persistence;

/// <summary>EF Core implementation of <see cref="IPeopleRepository"/>.</summary>
public sealed class PeopleRepository(PeopleDbContext db) : IPeopleRepository
{
    public Task<Person?> GetPersonByIdAsync(Guid academyId, Guid personId, CancellationToken ct = default) =>
        db.Persons.SingleOrDefaultAsync(x => x.AcademyId == academyId && x.Id == personId, ct);

    public async Task<IReadOnlyList<Person>> ListPersonsAsync(Guid academyId, CancellationToken ct = default) =>
        await db.Persons.AsNoTracking().Where(x => x.AcademyId == academyId).OrderBy(x => x.LastName).ThenBy(x => x.FirstName).ToListAsync(ct);

    public Task AddPersonAsync(Person person, CancellationToken ct = default) =>
        db.Persons.AddAsync(person, ct).AsTask();

    public Task<PersonAccountAssociation?> GetActiveAssociationByAccountAsync(Guid academyId, Guid academyAccountId, CancellationToken ct = default) =>
        db.PersonAccountAssociations.AsNoTracking().SingleOrDefaultAsync(x => x.AcademyId == academyId && x.AcademyAccountId == academyAccountId && x.IsActive, ct);

    public Task<bool> AssociationConflictExistsAsync(Guid academyId, Guid personId, Guid academyAccountId, CancellationToken ct = default) =>
        db.PersonAccountAssociations.AnyAsync(x => x.AcademyId == academyId && (x.PersonId == personId || x.AcademyAccountId == academyAccountId), ct);

    public Task AddAssociationAsync(PersonAccountAssociation association, CancellationToken ct = default) =>
        db.PersonAccountAssociations.AddAsync(association, ct).AsTask();

    public Task<StudentProfile?> GetStudentProfileAsync(Guid personId, CancellationToken ct = default) =>
        db.StudentProfiles.SingleOrDefaultAsync(x => x.PersonId == personId, ct);

    public Task AddStudentProfileAsync(StudentProfile profile, CancellationToken ct = default) =>
        db.StudentProfiles.AddAsync(profile, ct).AsTask();

    public Task<InstructorProfile?> GetInstructorProfileAsync(Guid personId, CancellationToken ct = default) =>
        db.InstructorProfiles.SingleOrDefaultAsync(x => x.PersonId == personId, ct);

    public Task AddInstructorProfileAsync(InstructorProfile profile, CancellationToken ct = default) =>
        db.InstructorProfiles.AddAsync(profile, ct).AsTask();

    public async Task<IReadOnlyList<StudentProfile>> ListStudentProfilesAsync(Guid academyId, CancellationToken ct = default) =>
        await db.StudentProfiles.AsNoTracking().Where(x => x.AcademyId == academyId).ToListAsync(ct);

    public async Task<IReadOnlyList<InstructorProfile>> ListInstructorProfilesAsync(Guid academyId, CancellationToken ct = default) =>
        await db.InstructorProfiles.AsNoTracking().Where(x => x.AcademyId == academyId).ToListAsync(ct);

    public async Task<IReadOnlyList<PersonAccountAssociation>> ListActiveAssociationsAsync(Guid academyId, CancellationToken ct = default) =>
        await db.PersonAccountAssociations.AsNoTracking().Where(x => x.AcademyId == academyId && x.IsActive).ToListAsync(ct);
}
