using System;
using Cohesio.BuildingBlocks.Domain.Entities;
using Cohesio.BuildingBlocks.Domain.Exceptions;
using Cohesio.BuildingBlocks.Domain.Identifiers;

namespace Cohesio.Tenancy.Domain;

/// <summary>Control Plane aggregate root representing an independently operated learning platform owned by one <see cref="Tenant"/>.</summary>
public sealed class Academy : AuditableGuidEntity
{
    private Academy() : base(Guid.Empty)
    {
        Name = string.Empty;
        DisplayName = string.Empty;
    }

    private Academy(Guid id, Guid tenantId, string name, string displayName) : base(id)
    {
        TenantId = tenantId;
        Name = name;
        DisplayName = displayName;
        Status = AcademyStatus.Active;
        ConcurrencyVersion = 1;
    }

    public Guid TenantId { get; private set; }
    public string Name { get; private set; }
    public string DisplayName { get; private set; }
    public AcademyStatus Status { get; private set; }
    public DateTimeOffset? ArchivedAtUtc { get; private set; }
    public long ConcurrencyVersion { get; private set; }

    /// <summary>Creates a new active <see cref="Academy"/> owned by <paramref name="tenantId"/>.</summary>
    public static Academy Create(Guid id, Guid tenantId, string name, string? displayName, DateTimeOffset nowUtc, ActorReference actor)
    {
        if (id == Guid.Empty || tenantId == Guid.Empty)
            throw new DomainRuleViolationException("AcademyId and TenantId are required.");
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        var trimmedName = name.Trim();
        var academy = new Academy(id, tenantId, trimmedName, string.IsNullOrWhiteSpace(displayName) ? trimmedName : displayName.Trim());
        academy.SetCreatedAudit(nowUtc.ToUniversalTime(), actor);
        return academy;
    }
}
