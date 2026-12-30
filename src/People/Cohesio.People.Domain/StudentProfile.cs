using System;
using Cohesio.BuildingBlocks.Domain.Entities;
using Cohesio.BuildingBlocks.Domain.Identifiers;

namespace Cohesio.People.Domain;

/// <summary>Student-specific profile owned by one <see cref="Person"/>.</summary>
public sealed class StudentProfile : AuditableGuidEntity
{
    private StudentProfile() : base(Guid.Empty)
    {
    }

    private StudentProfile(Guid id, Guid academyId, Guid personId, string? educationLevel, string? bio) : base(id)
    {
        AcademyId = academyId;
        PersonId = personId;
        EducationLevel = educationLevel;
        Bio = bio;
        IsActive = true;
    }

    public Guid AcademyId { get; private set; }
    public Guid PersonId { get; private set; }
    public string? EducationLevel { get; private set; }
    public string? Bio { get; private set; }
    public bool IsActive { get; private set; }

    /// <summary>Creates a StudentProfile for <paramref name="personId"/>.</summary>
    public static StudentProfile Create(Guid id, Guid academyId, Guid personId, string? educationLevel, string? bio, DateTimeOffset nowUtc, ActorReference actor)
    {
        var profile = new StudentProfile(id, academyId, personId, string.IsNullOrWhiteSpace(educationLevel) ? null : educationLevel.Trim(), string.IsNullOrWhiteSpace(bio) ? null : bio.Trim());
        profile.SetCreatedAudit(nowUtc.ToUniversalTime(), actor);
        return profile;
    }

    /// <summary>Updates student profile details.</summary>
    public void Update(string? educationLevel, string? bio, DateTimeOffset nowUtc, ActorReference actor)
    {
        EducationLevel = string.IsNullOrWhiteSpace(educationLevel) ? null : educationLevel.Trim();
        Bio = string.IsNullOrWhiteSpace(bio) ? null : bio.Trim();
        SetModifiedAudit(nowUtc.ToUniversalTime(), actor);
    }
}
