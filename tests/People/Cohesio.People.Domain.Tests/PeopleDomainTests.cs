using System;
using Cohesio.BuildingBlocks.Domain.Enums;
using Cohesio.BuildingBlocks.Domain.Exceptions;
using Cohesio.BuildingBlocks.Domain.Identifiers;
using Cohesio.People.Domain;
using Xunit;

namespace Cohesio.People.Domain.Tests;

/// <summary>Unit tests for People domain aggregates and invariants.</summary>
public sealed class PeopleDomainTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 30, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Person_normalizes_email_and_increments_concurrency_version_on_update()
    {
        var academyId = Guid.NewGuid();
        var actor = new ActorReference(Guid.NewGuid(), ActorType.Human, IdentityContext.Academy, academyId);

        var person = Person.Create(Guid.NewGuid(), academyId, " Layla ", " Hassan ", "LAYLA@Academy.Edu", "+20100", null, Now, actor);
        Assert.Equal("Layla", person.FirstName);
        Assert.Equal("layla@academy.edu", person.Email);
        Assert.Equal(1, person.ConcurrencyVersion);

        person.UpdateDetails("Dr. Layla", "Hassan", "dr.layla@academy.edu", null, "https://cdn/a.png", Now.AddMinutes(1), actor);
        Assert.Equal("dr.layla@academy.edu", person.Email);
        Assert.Equal(2, person.ConcurrencyVersion);

        Assert.Throws<DomainRuleViolationException>(() =>
            PersonAccountAssociation.Create(Guid.NewGuid(), Guid.Empty, person.Id, Guid.NewGuid(), Now, actor));
    }
}
