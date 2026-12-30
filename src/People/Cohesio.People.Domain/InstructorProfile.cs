using System;
using Cohesio.BuildingBlocks.Domain.Entities;
using Cohesio.BuildingBlocks.Domain.Identifiers;

namespace Cohesio.People.Domain;

/// <summary>Instructor-specific profile owned by one <see cref="Person"/>.</summary>
public sealed class InstructorProfile : AuditableGuidEntity
{
    private InstructorProfile() : base(Guid.Empty)
    {
    }

    private InstructorProfile(Guid id, Guid academyId, Guid personId, string? headline, string? biography, string? qualifications, string? areasOfExpertise) : base(id)
    {
        AcademyId = academyId;
        PersonId = personId;
        Headline = headline;
        Biography = biography;
        Qualifications = qualifications;
        AreasOfExpertise = areasOfExpertise;
        IsActive = true;
    }

    public Guid AcademyId { get; private set; }
    public Guid PersonId { get; private set; }
    public string? Headline { get; private set; }
    public string? Biography { get; private set; }
    public string? Qualifications { get; private set; }
    public string? AreasOfExpertise { get; private set; }
    public bool IsActive { get; private set; }

    /// <summary>Creates an InstructorProfile for <paramref name="personId"/>.</summary>
    public static InstructorProfile Create(Guid id, Guid academyId, Guid personId, string? headline, string? biography, string? qualifications, string? areasOfExpertise, DateTimeOffset nowUtc, ActorReference actor)
    {
        var profile = new InstructorProfile(id, academyId, personId, string.IsNullOrWhiteSpace(headline) ? null : headline.Trim(), string.IsNullOrWhiteSpace(biography) ? null : biography.Trim(), string.IsNullOrWhiteSpace(qualifications) ? null : qualifications.Trim(), string.IsNullOrWhiteSpace(areasOfExpertise) ? null : areasOfExpertise.Trim());
        profile.SetCreatedAudit(nowUtc.ToUniversalTime(), actor);
        return profile;
    }

    /// <summary>Updates instructor professional profile fields.</summary>
    public void Update(string? headline, string? biography, string? qualifications, string? areasOfExpertise, DateTimeOffset nowUtc, ActorReference actor)
    {
        Headline = string.IsNullOrWhiteSpace(headline) ? null : headline.Trim();
        Biography = string.IsNullOrWhiteSpace(biography) ? null : biography.Trim();
        Qualifications = string.IsNullOrWhiteSpace(qualifications) ? null : qualifications.Trim();
        AreasOfExpertise = string.IsNullOrWhiteSpace(areasOfExpertise) ? null : areasOfExpertise.Trim();
        SetModifiedAudit(nowUtc.ToUniversalTime(), actor);
    }
}
