using System;
using Cohesio.BuildingBlocks.Domain.Entities;
using Cohesio.BuildingBlocks.Domain.Exceptions;
using Cohesio.BuildingBlocks.Domain.Identifiers;

namespace Cohesio.Billing.Domain;

/// <summary>Logical commercial SaaS Plan whose price and entitlement terms live in immutable <see cref="PlanVersion"/> records.</summary>
public sealed class Plan : AuditableGuidEntity
{
    private Plan() : base(Guid.Empty)
    {
        Code = string.Empty;
        Name = string.Empty;
    }

    private Plan(Guid id, string code, string name, string? description) : base(id)
    {
        Code = code;
        Name = name;
        Description = description;
        Status = PlanStatus.Active;
    }

    public string Code { get; private set; }
    public string Name { get; private set; }
    public string? Description { get; private set; }
    public PlanStatus Status { get; private set; }

    /// <summary>Creates a new active commercial <see cref="Plan"/>.</summary>
    public static Plan Create(Guid id, string code, string name, string? description, DateTimeOffset nowUtc, ActorReference actor)
    {
        if (id == Guid.Empty)
            throw new DomainRuleViolationException("Plan ID cannot be empty.");
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        var plan = new Plan(id, code.Trim().ToLowerInvariant(), name.Trim(), string.IsNullOrWhiteSpace(description) ? null : description.Trim());
        plan.SetCreatedAudit(nowUtc.ToUniversalTime(), actor);
        return plan;
    }
}
