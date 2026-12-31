using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Cohesio.People.Domain;

namespace Cohesio.People.Application.Abstractions;

/// <summary>Persistence repository contract for the Academy-scoped People module.</summary>
public interface IPeopleRepository
{
    Task<Person?> GetPersonByIdAsync(Guid academyId, Guid personId, CancellationToken ct = default);
    Task<IReadOnlyList<Person>> ListPersonsAsync(Guid academyId, CancellationToken ct = default);
    Task AddPersonAsync(Person person, CancellationToken ct = default);

    Task<PersonAccountAssociation?> GetActiveAssociationByAccountAsync(Guid academyId, Guid academyAccountId, CancellationToken ct = default);
    Task<bool> AssociationConflictExistsAsync(Guid academyId, Guid personId, Guid academyAccountId, CancellationToken ct = default);
    Task AddAssociationAsync(PersonAccountAssociation association, CancellationToken ct = default);

    Task<StudentProfile?> GetStudentProfileAsync(Guid personId, CancellationToken ct = default);
    Task AddStudentProfileAsync(StudentProfile profile, CancellationToken ct = default);

    Task<InstructorProfile?> GetInstructorProfileAsync(Guid personId, CancellationToken ct = default);
    Task AddInstructorProfileAsync(InstructorProfile profile, CancellationToken ct = default);

    Task<IReadOnlyList<StudentProfile>> ListStudentProfilesAsync(Guid academyId, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<StudentProfile>>(Array.Empty<StudentProfile>());

    Task<IReadOnlyList<InstructorProfile>> ListInstructorProfilesAsync(Guid academyId, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<InstructorProfile>>(Array.Empty<InstructorProfile>());

    Task<IReadOnlyList<PersonAccountAssociation>> ListActiveAssociationsAsync(Guid academyId, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<PersonAccountAssociation>>(Array.Empty<PersonAccountAssociation>());
}
