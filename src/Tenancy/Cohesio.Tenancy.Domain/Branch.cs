using System;
using Cohesio.BuildingBlocks.Domain.Entities;
using Cohesio.BuildingBlocks.Domain.Exceptions;
using Cohesio.BuildingBlocks.Domain.Identifiers;

namespace Cohesio.Tenancy.Domain;

/// <summary>Represents a physical, virtual, or organizational Branch belonging to one <see cref="Academy"/>.</summary>
public sealed class Branch : AuditableGuidEntity
{
    private Branch() : base(Guid.Empty)
    {
        Name = string.Empty;
    }

    private Branch(Guid id, Guid academyId, string name, string? code, string? location) : base(id)
    {
        AcademyId = academyId;
        Name = name;
        Code = code;
        Location = location;
        Status = BranchStatus.Active;
        ConcurrencyVersion = 1;
    }

    public Guid AcademyId { get; private set; }
    public string Name { get; private set; }
    public string? Code { get; private set; }
    public string? Location { get; private set; }
    public BranchStatus Status { get; private set; }
    public DateTimeOffset? ArchivedAtUtc { get; private set; }
    public long ConcurrencyVersion { get; private set; }

    /// <summary>Creates an active <see cref="Branch"/> within <paramref name="academyId"/>.</summary>
    public static Branch Create(Guid id, Guid academyId, string name, string? code, string? location, DateTimeOffset nowUtc, ActorReference actor)
    {
        if (id == Guid.Empty || academyId == Guid.Empty)
            throw new DomainRuleViolationException("BranchId and AcademyId are required.");
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        var branch = new Branch(
            id,
            academyId,
            name.Trim(),
            string.IsNullOrWhiteSpace(code) ? null : code.Trim().ToUpperInvariant(),
            string.IsNullOrWhiteSpace(location) ? null : location.Trim());
        branch.SetCreatedAudit(nowUtc.ToUniversalTime(), actor);
        return branch;
    }
}
