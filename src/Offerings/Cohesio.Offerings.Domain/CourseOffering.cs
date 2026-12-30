using System;
using Cohesio.BuildingBlocks.Domain.Entities;
using Cohesio.BuildingBlocks.Domain.Exceptions;
using Cohesio.BuildingBlocks.Domain.Identifiers;

namespace Cohesio.Offerings.Domain;

/// <summary>Branch-scoped offering of a specific immutable published <c>CourseVersionId</c> (ADR-0006).</summary>
public sealed class CourseOffering : AuditableGuidEntity
{
    private CourseOffering() : base(Guid.Empty)
    {
        Title = string.Empty;
        Currency = "USD";
    }

    private CourseOffering(Guid id, Guid academyId, Guid branchId, Guid courseId, Guid courseVersionId, string title, OfferingDeliveryMode deliveryMode, decimal priceAmount, string currency, int? capacityLimit) : base(id)
    {
        AcademyId = academyId;
        BranchId = branchId;
        CourseId = courseId;
        CourseVersionId = courseVersionId;
        Title = title;
        DeliveryMode = deliveryMode;
        PriceAmount = priceAmount;
        Currency = currency;
        CapacityLimit = capacityLimit;
        Status = OfferingStatus.Draft;
        ConcurrencyVersion = 1;
    }

    public Guid AcademyId { get; private set; }
    public Guid BranchId { get; private set; }
    public Guid CourseId { get; private set; }
    public Guid CourseVersionId { get; private set; }
    public string Title { get; private set; }
    public OfferingDeliveryMode DeliveryMode { get; private set; }
    public decimal PriceAmount { get; private set; }
    public string Currency { get; private set; }
    public int? CapacityLimit { get; private set; }
    public OfferingStatus Status { get; private set; }
    public long ConcurrencyVersion { get; private set; }

    /// <summary>Creates a new Draft <see cref="CourseOffering"/> pinned to a published CourseVersion.</summary>
    public static CourseOffering Create(Guid id, Guid academyId, Guid branchId, Guid courseId, Guid courseVersionId, string title, OfferingDeliveryMode deliveryMode, decimal priceAmount, string currency, int? capacityLimit, DateTimeOffset nowUtc, ActorReference actor)
    {
        if (academyId == Guid.Empty || branchId == Guid.Empty || courseId == Guid.Empty || courseVersionId == Guid.Empty)
            throw new DomainRuleViolationException("AcademyId, BranchId, CourseId, and CourseVersionId are required.");
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        if (priceAmount < 0)
            throw new DomainRuleViolationException("PriceAmount cannot be negative.");
        if (capacityLimit is <= 0)
            throw new DomainRuleViolationException("CapacityLimit must be positive when specified.");

        var offering = new CourseOffering(
            id,
            academyId,
            branchId,
            courseId,
            courseVersionId,
            title.Trim(),
            deliveryMode,
            priceAmount,
            string.IsNullOrWhiteSpace(currency) ? "USD" : currency.Trim().ToUpperInvariant(),
            capacityLimit);

        offering.SetCreatedAudit(nowUtc.ToUniversalTime(), actor);
        return offering;
    }

    /// <summary>Publishes this CourseOffering so cohorts can open enrollment.</summary>
    public void Publish(DateTimeOffset nowUtc, ActorReference actor)
    {
        if (Status != OfferingStatus.Draft)
            throw new DomainRuleViolationException("Only Draft offerings can be published.");
        Status = OfferingStatus.Published;
        ConcurrencyVersion++;
        SetModifiedAudit(nowUtc.ToUniversalTime(), actor);
    }
}
