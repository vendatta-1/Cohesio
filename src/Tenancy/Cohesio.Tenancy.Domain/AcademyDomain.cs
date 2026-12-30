using System;
using Cohesio.BuildingBlocks.Domain.Entities;
using Cohesio.BuildingBlocks.Domain.Exceptions;
using Cohesio.BuildingBlocks.Domain.Identifiers;

namespace Cohesio.Tenancy.Domain;

/// <summary>Maps a unique normalized hostname to an <see cref="Academy"/> (ADR-0012).</summary>
public sealed class AcademyDomain : AuditableGuidEntity
{
    private AcademyDomain() : base(Guid.Empty)
    {
        Hostname = string.Empty;
        NormalizedHostname = string.Empty;
    }

    private AcademyDomain(Guid id, Guid academyId, string hostname, AcademyDomainType domainType, bool isPrimary) : base(id)
    {
        AcademyId = academyId;
        Hostname = hostname;
        NormalizedHostname = hostname.ToLowerInvariant();
        DomainType = domainType;
        IsPrimary = isPrimary;
        VerificationStatus = domainType == AcademyDomainType.PlatformManagedSubdomain
            ? DomainVerificationStatus.Verified
            : DomainVerificationStatus.Pending;
    }

    public Guid AcademyId { get; private set; }
    public string Hostname { get; private set; }
    public string NormalizedHostname { get; private set; }
    public AcademyDomainType DomainType { get; private set; }
    public bool IsPrimary { get; private set; }
    public DomainVerificationStatus VerificationStatus { get; private set; }
    public DateTimeOffset? VerifiedAtUtc { get; private set; }

    /// <summary>Creates a new domain registration for <paramref name="academyId"/>.</summary>
    public static AcademyDomain Create(Guid id, Guid academyId, string hostname, AcademyDomainType domainType, bool isPrimary, DateTimeOffset nowUtc, ActorReference actor)
    {
        if (id == Guid.Empty || academyId == Guid.Empty)
            throw new DomainRuleViolationException("DomainId and AcademyId are required.");
        ArgumentException.ThrowIfNullOrWhiteSpace(hostname);

        var utc = nowUtc.ToUniversalTime();
        var domain = new AcademyDomain(id, academyId, hostname.Trim().ToLowerInvariant(), domainType, isPrimary);
        if (domain.VerificationStatus == DomainVerificationStatus.Verified)
            domain.VerifiedAtUtc = utc;
        domain.SetCreatedAudit(utc, actor);
        return domain;
    }

    /// <summary>Sets or clears the primary flag.</summary>
    public void SetPrimary(bool isPrimary, DateTimeOffset nowUtc, ActorReference actor)
    {
        IsPrimary = isPrimary;
        SetModifiedAudit(nowUtc.ToUniversalTime(), actor);
    }
}
