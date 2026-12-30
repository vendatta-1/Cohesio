using System;
using Cohesio.BuildingBlocks.Domain.Entities;
using Cohesio.BuildingBlocks.Domain.Exceptions;
using Cohesio.BuildingBlocks.Domain.Identifiers;

namespace Cohesio.Tenancy.Domain;

/// <summary>Control Plane aggregate root representing a customer organization owning zero or more Academies.</summary>
public sealed class Tenant : AuditableGuidEntity
{
    private Tenant() : base(Guid.Empty)
    {
        Name = string.Empty;
        NormalizedName = string.Empty;
    }

    private Tenant(Guid id, string name, string? legalName, string? organizationType) : base(id)
    {
        Name = name;
        NormalizedName = name.ToUpperInvariant();
        LegalName = legalName;
        OrganizationType = organizationType;
        Status = TenantStatus.Active;
        ConcurrencyVersion = 1;
    }

    public string Name { get; private set; }
    public string NormalizedName { get; private set; }
    public string? LegalName { get; private set; }
    public string? OrganizationType { get; private set; }
    public TenantStatus Status { get; private set; }
    public DateTimeOffset? ArchivedAtUtc { get; private set; }
    public long ConcurrencyVersion { get; private set; }

    /// <summary>Creates a new active <see cref="Tenant"/> aggregate.</summary>
    public static Tenant Create(Guid id, string name, string? legalName, string? organizationType, DateTimeOffset nowUtc, ActorReference actor)
    {
        if (id == Guid.Empty)
            throw new DomainRuleViolationException("Tenant ID cannot be empty.");
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        var tenant = new Tenant(
            id,
            name.Trim(),
            string.IsNullOrWhiteSpace(legalName) ? null : legalName.Trim(),
            string.IsNullOrWhiteSpace(organizationType) ? null : organizationType.Trim());
        tenant.SetCreatedAudit(nowUtc.ToUniversalTime(), actor);
        return tenant;
    }

    /// <summary>Suspends an active Tenant.</summary>
    public void Suspend(DateTimeOffset nowUtc, ActorReference actor)
    {
        if (Status != TenantStatus.Active)
            throw new DomainRuleViolationException($"Cannot suspend a Tenant in '{Status}' status.");

        Status = TenantStatus.Suspended;
        ConcurrencyVersion++;
        SetModifiedAudit(nowUtc.ToUniversalTime(), actor);
    }

    /// <summary>Reactivates a suspended Tenant.</summary>
    public void Reactivate(DateTimeOffset nowUtc, ActorReference actor)
    {
        if (Status != TenantStatus.Suspended)
            throw new DomainRuleViolationException($"Cannot reactivate a Tenant in '{Status}' status.");

        Status = TenantStatus.Active;
        ConcurrencyVersion++;
        SetModifiedAudit(nowUtc.ToUniversalTime(), actor);
    }

    /// <summary>Archives a Tenant while preserving historical organizational records.</summary>
    public void Archive(DateTimeOffset nowUtc, ActorReference actor)
    {
        if (Status == TenantStatus.Archived)
            throw new DomainRuleViolationException("Tenant is already archived.");

        var utc = nowUtc.ToUniversalTime();
        Status = TenantStatus.Archived;
        ArchivedAtUtc = utc;
        ConcurrencyVersion++;
        SetModifiedAudit(utc, actor);
    }
}
