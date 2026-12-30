using System;
using Cohesio.BuildingBlocks.Domain.Entities;
using Cohesio.BuildingBlocks.Domain.Exceptions;
using Cohesio.BuildingBlocks.Domain.Identifiers;

namespace Cohesio.Billing.Domain;

/// <summary>Immutable published commercial pricing and entitlement definition for a <see cref="Plan"/>.</summary>
public sealed class PlanVersion : AuditableGuidEntity
{
    private PlanVersion() : base(Guid.Empty)
    {
        Currency = "USD";
    }

    private PlanVersion(Guid id, Guid planId, int versionNumber, decimal price, string currency, BillingInterval billingInterval, int maxAcademies, int maxBranchesPerAcademy, int maxUsers, DateTimeOffset publishedAtUtc)
        : base(id)
    {
        PlanId = planId;
        VersionNumber = versionNumber;
        Price = price;
        Currency = currency;
        BillingInterval = billingInterval;
        MaxAcademies = maxAcademies;
        MaxBranchesPerAcademy = maxBranchesPerAcademy;
        MaxUsers = maxUsers;
        PublishedAtUtc = publishedAtUtc;
        IsCurrent = true;
    }

    public Guid PlanId { get; private set; }
    public int VersionNumber { get; private set; }
    public decimal Price { get; private set; }
    public string Currency { get; private set; }
    public BillingInterval BillingInterval { get; private set; }
    public int MaxAcademies { get; private set; }
    public int MaxBranchesPerAcademy { get; private set; }
    public int MaxUsers { get; private set; }
    public bool IsCurrent { get; private set; }
    public DateTimeOffset PublishedAtUtc { get; private set; }

    /// <summary>Creates a published immutable <see cref="PlanVersion"/>.</summary>
    public static PlanVersion Create(Guid id, Guid planId, int versionNumber, decimal price, string currency, BillingInterval billingInterval, int maxAcademies, int maxBranchesPerAcademy, int maxUsers, DateTimeOffset nowUtc, ActorReference actor)
    {
        if (id == Guid.Empty || planId == Guid.Empty)
            throw new DomainRuleViolationException("PlanVersionId and PlanId are required.");
        if (versionNumber <= 0 || price < 0 || maxAcademies <= 0 || maxBranchesPerAcademy <= 0 || maxUsers <= 0)
            throw new DomainRuleViolationException("Invalid PlanVersion pricing or entitlement limits.");

        var utc = nowUtc.ToUniversalTime();
        var version = new PlanVersion(id, planId, versionNumber, price, string.IsNullOrWhiteSpace(currency) ? "USD" : currency.Trim().ToUpperInvariant(), billingInterval, maxAcademies, maxBranchesPerAcademy, maxUsers, utc);
        version.SetCreatedAudit(utc, actor);
        return version;
    }

    /// <summary>Marks this version as superseded by a newer published version.</summary>
    public void Supersede(DateTimeOffset nowUtc, ActorReference actor)
    {
        IsCurrent = false;
        SetModifiedAudit(nowUtc.ToUniversalTime(), actor);
    }
}
