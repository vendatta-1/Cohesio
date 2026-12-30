using System;
using Cohesio.BuildingBlocks.Domain.Entities;
using Cohesio.BuildingBlocks.Domain.Exceptions;
using Cohesio.BuildingBlocks.Domain.Identifiers;

namespace Cohesio.People.Domain;

/// <summary>1:1 association linking a <see cref="Person"/> to an Academy IAM <c>AcademyAccountId</c> (ADR-0008/0010).</summary>
public sealed class PersonAccountAssociation : AuditableGuidEntity
{
    private PersonAccountAssociation() : base(Guid.Empty)
    {
    }

    private PersonAccountAssociation(Guid id, Guid academyId, Guid personId, Guid academyAccountId, DateTimeOffset associatedAtUtc) : base(id)
    {
        AcademyId = academyId;
        PersonId = personId;
        AcademyAccountId = academyAccountId;
        AssociatedAtUtc = associatedAtUtc;
        IsActive = true;
    }

    public Guid AcademyId { get; private set; }
    public Guid PersonId { get; private set; }
    public Guid AcademyAccountId { get; private set; }
    public DateTimeOffset AssociatedAtUtc { get; private set; }
    public bool IsActive { get; private set; }

    /// <summary>Creates a new 1:1 link between <paramref name="personId"/> and <paramref name="academyAccountId"/>.</summary>
    public static PersonAccountAssociation Create(Guid id, Guid academyId, Guid personId, Guid academyAccountId, DateTimeOffset nowUtc, ActorReference actor)
    {
        if (academyId == Guid.Empty || personId == Guid.Empty || academyAccountId == Guid.Empty)
            throw new DomainRuleViolationException("AcademyId, PersonId, and AcademyAccountId are all required.");

        var utc = nowUtc.ToUniversalTime();
        var link = new PersonAccountAssociation(id, academyId, personId, academyAccountId, utc);
        link.SetCreatedAudit(utc, actor);
        return link;
    }
}
