using System;
using System.Threading.Tasks;
using Cohesio.BuildingBlocks.Domain.Enums;
using Cohesio.BuildingBlocks.Domain.Identifiers;
using Cohesio.People.Domain;
using Cohesio.People.Infrastructure.Persistence;
using Cohesio.People.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Cohesio.People.Infrastructure.Tests;

/// <summary>Infrastructure tests verifying <see cref="PeopleDbContext"/> schema and <see cref="PeopleInstructorChecker"/>.</summary>
public sealed class PeopleInfrastructureTests
{
    [Fact]
    public async Task PeopleDbContext_uses_people_schema_and_verifies_active_instructor_profile()
    {
        var now = new DateTimeOffset(2026, 12, 30, 12, 0, 0, TimeSpan.Zero);
        var academyId = Guid.NewGuid();
        var actor = new ActorReference(Guid.NewGuid(), ActorType.Human, IdentityContext.Academy, academyId);

        await using var db = new PeopleDbContext(new DbContextOptionsBuilder<PeopleDbContext>()
            .UseInMemoryDatabase($"people-infra-{Guid.NewGuid():N}").Options);

        Assert.Equal("people", db.Model.GetDefaultSchema());
        Assert.NotNull(db.Model.FindEntityType(typeof(Person)));
        Assert.NotNull(db.Model.FindEntityType(typeof(PersonAccountAssociation)));
        Assert.NotNull(db.Model.FindEntityType(typeof(StudentProfile)));
        Assert.NotNull(db.Model.FindEntityType(typeof(InstructorProfile)));

        var person = Person.Create(Guid.NewGuid(), academyId, "Sara", "Ali", "sara@edu.io", null, null, now, actor);
        var profile = InstructorProfile.Create(Guid.NewGuid(), academyId, person.Id, "Architect", null, null, "React", now, actor);
        db.Persons.Add(person);
        db.InstructorProfiles.Add(profile);
        await db.SaveChangesAsync();

        var checker = new PeopleInstructorChecker(db);
        Assert.True(await checker.HasActiveInstructorProfileAsync(academyId, person.Id));
        Assert.False(await checker.HasActiveInstructorProfileAsync(Guid.NewGuid(), person.Id));
    }
}
