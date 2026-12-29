using System;
using System.Collections.Generic;
using System.Linq;
using Cohesio.BuildingBlocks.Domain.Entities;
using Cohesio.BuildingBlocks.Domain.Enums;
using Cohesio.BuildingBlocks.Domain.Exceptions;
using Cohesio.BuildingBlocks.Domain.Identifiers;
using Cohesio.IAM.Domain.Platform.Operators;
using Cohesio.IAM.Domain.Platform.Permissions;
using Cohesio.IAM.Domain.Platform.Roles.Events;

namespace Cohesio.IAM.Domain.Platform.Roles;

/// <summary>
/// Represents a named collection of explicit Platform Permissions.
/// </summary>
public sealed class PlatformRole : AggregateRoot<PlatformRoleId>
{
    private readonly List<PlatformRolePermission> _permissions = [];

    private PlatformRole() : base(default)
    {
        Code = null!;
        Name = string.Empty;
        Description = string.Empty;
    }

    private PlatformRole(
        PlatformRoleId id,
        PlatformRoleCode code,
        string name,
        string description,
        bool isSystemDefined)
        : base(id)
    {
        Code = code;
        Name = name;
        Description = description;
        IsSystemDefined = isSystemDefined;
        Status = PlatformRoleStatus.Active;
        Version = 1;
    }

    public PlatformRoleCode Code { get; private set; }
    public string Name { get; private set; }
    public string Description { get; private set; }
    public bool IsSystemDefined { get; private set; }
    public PlatformRoleStatus Status { get; private set; }
    public int Version { get; private set; }

    public IReadOnlyCollection<PlatformRolePermission> Permissions => _permissions.AsReadOnly();

    public bool IsActive => Status == PlatformRoleStatus.Active;

    public static PlatformRole Create(
        PlatformRoleId id,
        PlatformRoleCode code,
        string name,
        string description,
        bool isSystemDefined,
        DateTimeOffset createdAtUtc,
        ActorReference createdBy)
    {
        if (id.IsEmpty)
            throw new ArgumentException("Platform role ID cannot be empty.", nameof(id));
        ArgumentNullException.ThrowIfNull(code);
        var normalizedName = NormalizeText(name, "Role name", 150);
        var normalizedDescription = NormalizeText(description, "Role description", 500);
        EnsurePlatformActor(createdBy);

        var utcNow = createdAtUtc.ToUniversalTime();
        var role = new PlatformRole(id, code, normalizedName, normalizedDescription, isSystemDefined);
        role.SetCreatedAudit(utcNow, createdBy);
        role.RaiseDomainEvent(new PlatformRoleCreated(id, code, isSystemDefined, createdBy, utcNow));

        return role;
    }

    public void UpdateDetails(
        string name,
        string description,
        DateTimeOffset updatedAtUtc,
        ActorReference updatedBy)
    {
        EnsurePlatformActor(updatedBy);

        if (IsSystemDefined && updatedBy.ActorType == ActorType.Human && Status == PlatformRoleStatus.Inactive)
            throw new DomainRuleViolationException("Cannot modify an inactive system-defined role.");

        Name = NormalizeText(name, "Role name", 150);
        Description = NormalizeText(description, "Role description", 500);
        Version = checked(Version + 1);

        var utcNow = updatedAtUtc.ToUniversalTime();
        SetModifiedAudit(utcNow, updatedBy);
        RaiseDomainEvent(new PlatformRoleUpdated(Id, updatedBy, utcNow));
    }

    public void AddPermission(
        PlatformPermission permission,
        DateTimeOffset assignedAtUtc,
        ActorReference assignedBy,
        PlatformOperatorId? assignedByOperatorId = null)
    {
        ArgumentNullException.ThrowIfNull(permission);
        EnsurePlatformActor(assignedBy);

        if (!permission.IsActive)
            throw new DomainRuleViolationException($"Permission '{permission.Code}' is not active and cannot be added to a role.");

        if (_permissions.Any(p => p.PermissionId == permission.Id))
            throw new DomainRuleViolationException($"Role '{Code}' already contains permission '{permission.Code}'.");

        var utcNow = assignedAtUtc.ToUniversalTime();
        _permissions.Add(new PlatformRolePermission(Id, permission.Id, utcNow, assignedByOperatorId));
        Version = checked(Version + 1);

        SetModifiedAudit(utcNow, assignedBy);
        RaiseDomainEvent(new PlatformRolePermissionAdded(Id, permission.Id, permission.Code, assignedBy, utcNow));
    }

    public void RemovePermission(
        PlatformPermissionId permissionId,
        DateTimeOffset removedAtUtc,
        ActorReference removedBy)
    {
        if (permissionId.IsEmpty)
            throw new ArgumentException("Platform permission ID cannot be empty.", nameof(permissionId));
        EnsurePlatformActor(removedBy);

        var existing = _permissions.FirstOrDefault(p => p.PermissionId == permissionId)
            ?? throw new DomainRuleViolationException($"Role '{Code}' does not contain permission '{permissionId.Value}'.");

        _permissions.Remove(existing);
        Version = checked(Version + 1);

        var utcNow = removedAtUtc.ToUniversalTime();
        SetModifiedAudit(utcNow, removedBy);
        RaiseDomainEvent(new PlatformRolePermissionRemoved(Id, permissionId, removedBy, utcNow));
    }

    public void Deactivate(DateTimeOffset deactivatedAtUtc, ActorReference actor)
    {
        EnsurePlatformActor(actor);

        if (Status == PlatformRoleStatus.Inactive)
            throw new DomainRuleViolationException($"Platform role '{Code}' is already inactive.");

        var utcNow = deactivatedAtUtc.ToUniversalTime();
        Status = PlatformRoleStatus.Inactive;
        Version = checked(Version + 1);
        SetModifiedAudit(utcNow, actor);
        RaiseDomainEvent(new PlatformRoleDeactivated(Id, actor, utcNow));
    }

    public void Reactivate(DateTimeOffset reactivatedAtUtc, ActorReference actor)
    {
        EnsurePlatformActor(actor);

        if (Status == PlatformRoleStatus.Active)
            throw new DomainRuleViolationException($"Platform role '{Code}' is already active.");

        var utcNow = reactivatedAtUtc.ToUniversalTime();
        Status = PlatformRoleStatus.Active;
        Version = checked(Version + 1);
        SetModifiedAudit(utcNow, actor);
        RaiseDomainEvent(new PlatformRoleReactivated(Id, actor, utcNow));
    }

    public bool HasPermission(PlatformPermissionId permissionId) =>
        _permissions.Any(p => p.PermissionId == permissionId);

    private static string NormalizeText(string value, string fieldName, int maxLength)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        var trimmed = value.Trim();
        if (trimmed.Length > maxLength)
            throw new DomainRuleViolationException($"{fieldName} cannot exceed {maxLength} characters.");
        return trimmed;
    }

    private static void EnsurePlatformActor(ActorReference actor)
    {
        ArgumentNullException.ThrowIfNull(actor);
        if (actor.IdentityContext != IdentityContext.Platform)
            throw new DomainRuleViolationException("Platform IAM operations require a Platform-context actor.");
    }
}
