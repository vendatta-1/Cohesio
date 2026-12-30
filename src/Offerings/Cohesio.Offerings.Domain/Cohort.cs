using System;
using Cohesio.BuildingBlocks.Domain.Entities;
using Cohesio.BuildingBlocks.Domain.Exceptions;
using Cohesio.BuildingBlocks.Domain.Identifiers;

namespace Cohesio.Offerings.Domain;

/// <summary>Concrete enrollable cohort/batch running under a <see cref="CourseOffering"/>.</summary>
public sealed class Cohort : AuditableGuidEntity
{
    private Cohort() : base(Guid.Empty)
    {
        Name = string.Empty;
        TimeZone = "UTC";
    }

    private Cohort(Guid id, Guid academyId, Guid branchId, Guid courseOfferingId, string name, DateTimeOffset startsAtUtc, DateTimeOffset? endsAtUtc, int? capacityLimit, string timeZone) : base(id)
    {
        AcademyId = academyId;
        BranchId = branchId;
        CourseOfferingId = courseOfferingId;
        Name = name;
        StartsAtUtc = startsAtUtc;
        EndsAtUtc = endsAtUtc;
        CapacityLimit = capacityLimit;
        TimeZone = timeZone;
        Status = OfferingStatus.Draft;
    }

    public Guid AcademyId { get; private set; }
    public Guid BranchId { get; private set; }
    public Guid CourseOfferingId { get; private set; }
    public string Name { get; private set; }
    public DateTimeOffset StartsAtUtc { get; private set; }
    public DateTimeOffset? EndsAtUtc { get; private set; }
    public int? CapacityLimit { get; private set; }
    public string TimeZone { get; private set; }
    public OfferingStatus Status { get; private set; }

    /// <summary>Creates a new Draft <see cref="Cohort"/>.</summary>
    public static Cohort Create(Guid id, Guid academyId, Guid branchId, Guid courseOfferingId, string name, DateTimeOffset startsAtUtc, DateTimeOffset? endsAtUtc, int? capacityLimit, string? timeZone, DateTimeOffset nowUtc, ActorReference actor)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        if (endsAtUtc is not null && endsAtUtc <= startsAtUtc)
            throw new DomainRuleViolationException("Cohort end date must be after start date.");
        if (capacityLimit is <= 0)
            throw new DomainRuleViolationException("CapacityLimit must be positive when specified.");

        var cohort = new Cohort(id, academyId, branchId, courseOfferingId, name.Trim(), startsAtUtc.ToUniversalTime(), endsAtUtc?.ToUniversalTime(), capacityLimit, string.IsNullOrWhiteSpace(timeZone) ? "UTC" : timeZone.Trim());
        cohort.SetCreatedAudit(nowUtc.ToUniversalTime(), actor);
        return cohort;
    }

    /// <summary>Opens this cohort for learner enrollment.</summary>
    public void Publish(DateTimeOffset nowUtc, ActorReference actor)
    {
        if (Status != OfferingStatus.Draft)
            throw new DomainRuleViolationException("Only Draft cohorts can be published.");
        Status = OfferingStatus.Published;
        SetModifiedAudit(nowUtc.ToUniversalTime(), actor);
    }
}
